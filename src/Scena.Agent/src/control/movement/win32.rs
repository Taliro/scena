use std::io;

use windows_sys::Win32::UI::WindowsAndMessaging::{
    IsIconic, IsZoomed, SW_SHOWNOACTIVATE, SWP_NOACTIVATE, SWP_NOZORDER, SWP_SHOWWINDOW,
    SetWindowPos, ShowWindow,
};

use crate::catalog::WindowBounds;
use crate::control::handle::parse_live_handle;
use crate::control::movement::frame::compensate_for_invisible_frame;
use crate::control::movement::presentation::WindowPresentation;
use crate::control::{ControlError, WindowMover};

pub struct Win32WindowMover;

impl WindowMover for Win32WindowMover {
    fn move_window(&self, handle: &str, bounds: WindowBounds) -> Result<(), ControlError> {
        if bounds.width <= 0 || bounds.height <= 0 {
            return Err(ControlError::InvalidBounds {
                width: bounds.width,
                height: bounds.height,
            });
        }

        let window = parse_live_handle(handle)?;
        // A maximized or minimized window ignores direct geometry as its
        // visible bounds. SW_SHOWNOACTIVATE restores its normal presentation
        // without stealing focus; unlike SW_RESTORE it does not activate it.
        // Win32 has no safe per-call switch for globally configured desktop
        // animations, so Scena deliberately avoids AnimateWindow and global
        // animation policy changes.
        // SAFETY: window is a validated live HWND and neither call retains it.
        let presentation = unsafe {
            WindowPresentation::from_native_flags(IsIconic(window) != 0, IsZoomed(window) != 0)
        };
        if presentation.requires_restoration() {
            // ShowWindow's return value reports prior visibility, not success.
            // SAFETY: window remains live and SW_SHOWNOACTIVATE preserves focus.
            unsafe { ShowWindow(window, SW_SHOWNOACTIVATE) };
        }

        let outer_bounds = compensate_for_invisible_frame(window, bounds);

        // SAFETY: window is a live HWND. SetWindowPos does not retain it and
        // flags preserve focus and z-order while applying geometry directly.
        let succeeded = unsafe {
            SetWindowPos(
                window,
                std::ptr::null_mut(),
                outer_bounds.left,
                outer_bounds.top,
                outer_bounds.width,
                outer_bounds.height,
                SWP_NOACTIVATE | SWP_NOZORDER | SWP_SHOWWINDOW,
            )
        };
        if succeeded == 0 {
            return Err(ControlError::OperationFailed {
                operation: "move",
                handle: handle.to_owned(),
                source: io::Error::last_os_error(),
            });
        }

        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rejects_non_positive_geometry_before_native_lookup() {
        let result = Win32WindowMover.move_window(
            "not-a-handle",
            WindowBounds {
                left: 0,
                top: 0,
                width: 0,
                height: 600,
            },
        );

        assert!(matches!(result, Err(ControlError::InvalidBounds { .. })));
    }
}
