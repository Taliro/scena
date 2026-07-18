use windows_sys::Win32::UI::WindowsAndMessaging::{SW_HIDE, ShowWindow};

use crate::control::handle::parse_live_handle;
use crate::control::{ControlError, WindowVisibility};

pub struct Win32WindowVisibility;

impl WindowVisibility for Win32WindowVisibility {
    fn hide(&self, handle: &str) -> Result<(), ControlError> {
        let window = parse_live_handle(handle)?;
        // SAFETY: window is a live HWND and ShowWindow does not retain it.
        // SW_HIDE is immediate and has no minimize/restore animation.
        unsafe { ShowWindow(window, SW_HIDE) };
        Ok(())
    }
}
