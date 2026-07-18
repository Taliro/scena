use std::ffi::c_void;

use windows_sys::Win32::Foundation::HWND;
use windows_sys::Win32::UI::WindowsAndMessaging::IsWindow;

use super::ControlError;

pub(super) fn parse_live_handle(handle: &str) -> Result<HWND, ControlError> {
    let hexadecimal = handle
        .strip_prefix("0x")
        .or_else(|| handle.strip_prefix("0X"))
        .ok_or_else(|| ControlError::InvalidHandle(handle.to_owned()))?;
    let value = usize::from_str_radix(hexadecimal, 16)
        .map_err(|_| ControlError::InvalidHandle(handle.to_owned()))?;

    if value == 0 {
        return Err(ControlError::InvalidHandle(handle.to_owned()));
    }

    let window = value as *mut c_void;
    // SAFETY: the parsed value is only used after Win32 confirms it currently
    // represents a live HWND in this desktop session.
    if unsafe { IsWindow(window) } == 0 {
        return Err(ControlError::WindowNotFound(handle.to_owned()));
    }

    Ok(window)
}

pub(super) fn format_optional_handle(handle: HWND) -> Option<String> {
    (!handle.is_null()).then(|| format!("0x{:X}", handle as usize))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rejects_a_malformed_handle_before_native_lookup() {
        assert!(matches!(
            parse_live_handle("window-42"),
            Err(ControlError::InvalidHandle(_))
        ));
    }
}
