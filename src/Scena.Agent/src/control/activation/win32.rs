use windows_sys::Win32::UI::WindowsAndMessaging::{
    GetForegroundWindow, IsIconic, SW_RESTORE, SW_SHOW, SetForegroundWindow, ShowWindow,
};

use crate::control::handle::{format_optional_handle, parse_live_handle};
use crate::control::{ControlError, WindowActivator};

pub struct Win32WindowActivator;

impl WindowActivator for Win32WindowActivator {
    fn activate(&self, handle: &str) -> Result<Option<String>, ControlError> {
        let window = parse_live_handle(handle)?;

        // SAFETY: GetForegroundWindow returns either a live HWND or null. The
        // target has already passed IsWindow and none of these calls retain it.
        let previous = unsafe { GetForegroundWindow() };
        unsafe {
            if IsIconic(window) != 0 {
                ShowWindow(window, SW_RESTORE);
            } else {
                ShowWindow(window, SW_SHOW);
            }

            if SetForegroundWindow(window) == 0 {
                return Err(ControlError::ForegroundDenied(handle.to_owned()));
            }
        }

        Ok(format_optional_handle(previous))
    }
}
