// Core
use std::io::{BufRead, BufReader};
use std::os::windows::io::OwnedHandle;
use std::os::windows::process::CommandExt;
use std::path::PathBuf;
use std::process::{Child, Command, Stdio};
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Mutex};
use std::thread;
use std::time::{Duration, Instant};
// Domain
use crate::frames::{Columns, Frames};
// Adapters
use crate::job;

struct Capture {
    child: Child,
    helper: PathBuf,
    session: String,
    frames: Arc<Mutex<Frames>>,
    denied: Arc<AtomicBool>,
    _job: OwnedHandle,
}

static CAPTURE: Mutex<Option<Capture>> = Mutex::new(None);

fn command(path: &PathBuf) -> Command {
    let mut command = Command::new(path);
    command.creation_flags(0x0800_0000).stdin(Stdio::null());
    command
}

// 0 off, 1 running, 2 ETW access denied, 3 missing helper, 4 capture failed.
#[no_mangle]
pub extern "C" fn monitor_capture_start(session_id: u32) -> i32 {
    let mut slot = CAPTURE.lock().unwrap();
    if slot.is_some() { return 1; }
    let Ok(mut helper) = std::env::current_exe() else { return 3 };
    helper.set_file_name("PresentMon.exe");
    if !helper.is_file() { return 3; }
    let session = format!("ChepioMonitor-Display-{session_id}");
    let child = command(&helper)
        .args(["--session_name", &session, "--stop_existing_session", "--output_stdout",
               "--no_console_stats", "--v2_metrics", "--write_display_metadata", "--exclude_dropped",
               "--no_track_input", "--no_track_gpu", "--exclude", "dwm.exe",
               "--exclude", "ChepioMonitor.exe"])
        .stdout(Stdio::piped()).stderr(Stdio::piped()).spawn();
    let Ok(mut child) = child else { return 4 };
    let Ok(job) = job::own(&child) else {
        let _ = child.kill();
        let _ = child.wait();
        return 4;
    };
    let stdout = child.stdout.take().unwrap();
    let stderr = child.stderr.take().unwrap();
    let frames = Arc::new(Mutex::new(Frames::default()));
    let reader_frames = Arc::clone(&frames);
    thread::spawn(move || {
        let mut reader = BufReader::new(stdout);
        let mut buffer = Vec::with_capacity(512);
        let mut columns = None;
        loop {
            buffer.clear();
            if !matches!(reader.read_until(b'\n', &mut buffer), Ok(1..)) { break; }
            let fields: Vec<_> = buffer.trim_ascii_end().split(|b| *b == b',').collect();
            if let Some(header) = columns.as_ref() {
                reader_frames.lock().unwrap().record(header, &fields, Instant::now());
            } else {
                columns = Columns::from_header(&fields);
            }
        }
    });
    let denied = Arc::new(AtomicBool::new(false));
    let reader_denied = Arc::clone(&denied);
    thread::spawn(move || {
        for line in BufReader::new(stderr).lines().map_while(Result::ok) {
            let message = line.to_ascii_lowercase();
            if ["access denied", "access is denied", "administrator", "privilege", "performance log users", "0x00000005"]
                .iter().any(|needle| message.contains(needle)) {
                reader_denied.store(true, Ordering::Release);
            }
        }
    });
    *slot = Some(Capture { child, session, helper, frames, denied, _job: job });
    1
}

#[no_mangle]
pub extern "C" fn monitor_capture_state() -> i32 {
    let mut slot = CAPTURE.lock().unwrap();
    let Some(capture) = slot.as_mut() else { return 0 };
    match capture.child.try_wait() {
        Ok(None) => 1,
        Ok(Some(status)) if status.code() == Some(5) || capture.denied.load(Ordering::Acquire) => 2,
        _ => 4,
    }
}

#[no_mangle]
pub extern "C" fn monitor_frame_rate(pid: u32, display: u32) -> f64 {
    let slot = CAPTURE.lock().unwrap();
    let Some(capture) = slot.as_ref() else { return -1.0 };
    let rate = capture.frames.lock().unwrap().rate(pid, display, Instant::now());
    rate.unwrap_or(-1.0)
}

fn finish(child: &mut Child, deadline: Instant) {
    while Instant::now() < deadline {
        if !matches!(child.try_wait(), Ok(None)) { return; }
        thread::sleep(Duration::from_millis(25));
    }
    let _ = child.kill();
    let _ = child.wait();
}

#[no_mangle]
pub extern "C" fn monitor_capture_stop() {
    let mut slot = CAPTURE.lock().unwrap();
    let Some(mut capture) = slot.take() else { return };
    if matches!(capture.child.try_wait(), Ok(None)) {
        let deadline = Instant::now() + Duration::from_secs(2);
        if let Ok(mut stop) = command(&capture.helper)
            .args(["--session_name", &capture.session, "--terminate_existing_session"])
            .stdout(Stdio::null()).stderr(Stdio::null()).spawn() {
            finish(&mut stop, deadline);
        }
        finish(&mut capture.child, deadline);
    }
}
