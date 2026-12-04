// Core
use std::collections::{HashMap, VecDeque};
use std::time::{Duration, Instant};

const WINDOW: Duration = Duration::from_secs(2);
pub const UNKNOWN_DISPLAY: u32 = u32::MAX;

pub struct Columns {
    count: usize,
    pid: usize,
    chain: usize,
    display: Option<usize>,
    duration: usize,
}

impl Columns {
    pub fn from_header(fields: &[&[u8]]) -> Option<Self> {
        let find = |name: &[u8]| fields.iter().position(|field| *field == name);
        Some(Self {
            count: fields.len(),
            pid: find(b"ProcessID")?,
            chain: find(b"SwapChainAddress")?,
            display: find(b"VidPnSourceId"),
            duration: find(b"DisplayedTime")?,
        })
    }

    fn observation(&self, fields: &[&[u8]]) -> Option<((u32, u64, u32), f64)> {
        // PresentMon prints the leading executable name unquoted, even if it contains a comma.
        let offset = fields.len().checked_sub(self.count)?;
        let field = |idx| std::str::from_utf8(fields[offset + idx]).ok();
        let pid = field(self.pid)?.parse().ok()?;
        let address = field(self.chain)?.trim_start_matches("0x");
        let chain = u64::from_str_radix(address, 16).ok()?;
        let display = self.display.and_then(field).and_then(|v| v.parse().ok()).unwrap_or(UNKNOWN_DISPLAY);
        let ms: f64 = field(self.duration)?.parse().ok()?;
        (ms.is_finite() && ms > 0.0).then_some(((pid, chain, display), ms))
    }
}

#[derive(Default)]
pub struct Frames {
    streams: HashMap<(u32, u64, u32), VecDeque<(Instant, f64)>>,
    last_cleanup: Option<Instant>,
}

impl Frames {
    pub fn record(&mut self, columns: &Columns, fields: &[&[u8]], now: Instant) {
        let Some((key, ms)) = columns.observation(fields) else { return };
        if self.last_cleanup.is_none_or(|last| now.duration_since(last) >= WINDOW) {
            self.streams.retain(|_, samples| samples.back().is_some_and(|s| now.duration_since(s.0) < WINDOW));
            self.last_cleanup = Some(now);
        }
        let samples = self.streams.entry(key).or_default();
        while samples.front().is_some_and(|s| now.duration_since(s.0) >= WINDOW) {
            samples.pop_front();
        }
        samples.push_back((now, ms));
    }

    pub fn rate(&self, pid: u32, display: u32, now: Instant) -> Option<f64> {
        self.streams.iter()
            .filter(|((process, _, screen), _)| *process == pid &&
                (display == UNKNOWN_DISPLAY || *screen == UNKNOWN_DISPLAY || *screen == display))
            .filter_map(|(_, samples)| {
                let mut count = 0;
                let mut duration = 0.0;
                for (_, ms) in samples.iter().rev().take_while(|s| now.duration_since(s.0) < WINDOW) {
                    count += 1;
                    duration += ms;
                }
                (count >= 2).then(|| (count, 1000.0 * f64::from(count) / duration))
            })
            .max_by_key(|(count, _)| *count)
            .map(|(_, fps)| fps)
    }
}

#[cfg(test)]
mod tests {
    // Core
    use super::*;

    #[test]
    fn isolates_process_chain_and_screen_and_expires() {
        let start = Instant::now();
        let header = Columns::from_header(&[b"Application", b"ProcessID", b"SwapChainAddress", b"VidPnSourceId", b"DisplayedTime"]).unwrap();
        let mut frames = Frames::default();
        for line in ["game.exe,8,0x1,2,10", "game.exe,8,0x1,2,30", "game.exe,8,0x1,2,20",
                     "game.exe,8,0x2,2,1", "game.exe,8,0x1,3,5", "game.exe,8,0x1,3,5",
                     "a,b.exe,9,0xA,2,25", "a,b.exe,9,0xA,2,25", "game.exe,8,0x1,2,NA",
                     "game.exe,8,0x1,2,0", "game.exe,8,0x1,2,NaN", "partial"] {
            frames.record(&header, &line.as_bytes().split(|b| *b == b',').collect::<Vec<_>>(), start);
        }
        assert_eq!(frames.rate(8, 2, start), Some(50.0));
        assert_eq!(frames.rate(8, 3, start), Some(200.0));
        assert_eq!(frames.rate(9, 2, start), Some(40.0));
        assert_eq!(frames.rate(8, 4, start), None);
        assert_eq!(frames.rate(8, 2, start + WINDOW), None);
    }

    #[test]
    fn reads_headers_by_name_and_accepts_missing_display_metadata() {
        let header = Columns::from_header(&[b"Application", b"DisplayedTime", b"SwapChainAddress", b"ProcessID"]).unwrap();
        let mut frames = Frames::default();
        let now = Instant::now();
        for ms in [b"16.0", b"24.0"] {
            frames.record(&header, &[b"game", ms, b"0x5", b"12"], now);
        }
        assert_eq!(frames.rate(12, 0, now), Some(50.0));
        assert!(Columns::from_header(&[b"Application", b"FrameTime"]).is_none());
    }
}
