use std::io;

use windows_sys::Win32::Foundation::ERROR_ACCESS_DENIED;
use windows_sys::Win32::UI::HiDpi::{
    AreDpiAwarenessContextsEqual, DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2,
    GetThreadDpiAwarenessContext, SetProcessDpiAwarenessContext,
};

use super::ProcessDpiAwareness;

pub struct Win32ProcessDpiAwareness;

impl ProcessDpiAwareness for Win32ProcessDpiAwareness {
    fn initialize(&self) -> io::Result<()> {
        // SAFETY: this is the first Win32 policy call made by the bootstrap.
        // The constant is a system-defined pseudo-handle and is never owned.
        let configured =
            unsafe { SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2) };
        if configured != 0 {
            return Ok(());
        }

        let source = io::Error::last_os_error();
        // Windows reports access denied when the process policy was already
        // established (for example by a manifest). That is harmless only when
        // the effective context is exactly the policy Scena requires.
        // SAFETY: both functions only inspect DPI pseudo-handles for this
        // thread and do not retain application-owned memory.
        let already_per_monitor_v2 = unsafe {
            AreDpiAwarenessContextsEqual(
                GetThreadDpiAwarenessContext(),
                DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2,
            ) != 0
        };
        if can_continue_after_failure(source.raw_os_error(), already_per_monitor_v2) {
            return Ok(());
        }

        Err(io::Error::new(
            source.kind(),
            format!("could not enable Per-Monitor-V2 DPI awareness: {source}"),
        ))
    }
}

fn can_continue_after_failure(error_code: Option<i32>, already_per_monitor_v2: bool) -> bool {
    error_code == Some(ERROR_ACCESS_DENIED as i32) && already_per_monitor_v2
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn accepts_access_denied_when_target_policy_is_already_effective() {
        assert!(can_continue_after_failure(
            Some(ERROR_ACCESS_DENIED as i32),
            true
        ));
    }

    #[test]
    fn rejects_access_denied_when_an_incompatible_policy_is_effective() {
        assert!(!can_continue_after_failure(
            Some(ERROR_ACCESS_DENIED as i32),
            false
        ));
    }

    #[test]
    fn rejects_unrelated_native_failures() {
        assert!(!can_continue_after_failure(Some(87), true));
    }
}
