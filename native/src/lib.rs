mod capture;
mod frames;
mod job;

// Core
use std::mem::size_of;
use std::sync::Mutex;

#[repr(C)]
#[derive(Default)]
struct MemoryStatus {
    length: u32,
    load: u32,
    total: u64,
    available: u64,
    other: [u64; 5],
}

#[link(name = "kernel32")]
extern "system" {
    fn GetSystemTimes(idle: *mut u64, kernel: *mut u64, user: *mut u64) -> i32;
    fn GlobalMemoryStatusEx(status: *mut MemoryStatus) -> i32;
}

#[repr(C)]
pub struct SystemSample {
    pub cpu_percent: f64,
    pub total_bytes: u64,
    pub available_bytes: u64,
}

static PREVIOUS: Mutex<Option<(u64, u64)>> = Mutex::new(None);

fn cpu_usage(previous: (u64, u64), current: (u64, u64)) -> Option<f64> {
    let total = current.1.checked_sub(previous.1)?;
    let idle = current.0.checked_sub(previous.0)?;
    (total > 0 && idle <= total).then(|| 100.0 * (total - idle) as f64 / total as f64)
}

/// # Safety
/// The caller supplies one writable, aligned SystemSample for the duration of this call.
#[no_mangle]
pub unsafe extern "C" fn monitor_system(out: *mut SystemSample) {
    let Some(out) = out.as_mut() else { return };
    let mut memory = MemoryStatus { length: size_of::<MemoryStatus>() as u32, ..Default::default() };
    let (mut idle, mut kernel, mut user) = (0, 0, 0);
    out.cpu_percent = -1.0;
    if GetSystemTimes(&mut idle, &mut kernel, &mut user) != 0 {
        let current = (idle, kernel + user);
        if let Some(last) = PREVIOUS.lock().unwrap().replace(current) {
            out.cpu_percent = cpu_usage(last, current).unwrap_or(-1.0);
        }
    }
    if GlobalMemoryStatusEx(&mut memory) != 0 {
        out.total_bytes = memory.total;
        out.available_bytes = memory.available;
    } else {
        out.total_bytes = 0;
        out.available_bytes = 0;
    }
}

#[cfg(test)]
mod tests {
    // Core
    use super::*;

    #[test]
    fn cpu_idle_is_included_in_kernel_and_first_sample_has_no_delta() {
        assert_eq!(cpu_usage((100, 200), (150, 400)), Some(75.0));
        assert_eq!(cpu_usage((10, 20), (10, 20)), None);
        assert_eq!(cpu_usage((10, 20), (5, 25)), None);
        assert_eq!(size_of::<MemoryStatus>(), 64);
    }
}
