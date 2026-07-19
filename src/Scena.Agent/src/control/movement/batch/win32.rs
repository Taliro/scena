use std::io;

use windows_sys::Win32::Foundation::HWND;
use windows_sys::Win32::UI::WindowsAndMessaging::{
    BeginDeferWindowPos, DeferWindowPos, EndDeferWindowPos, IsIconic, IsZoomed, SW_SHOWNOACTIVATE,
    SWP_NOACTIVATE, SWP_NOZORDER, SWP_SHOWWINDOW, ShowWindow,
};

use crate::control::handle::parse_live_handle;
use crate::control::movement::frame::compensate_for_invisible_frame;
use crate::control::movement::presentation::WindowPresentation;
use crate::control::{ControlError, WindowBatchMover, WindowMove};

pub struct Win32WindowBatchMover;

impl WindowBatchMover for Win32WindowBatchMover {
    fn move_windows(&self, windows: &[WindowMove]) -> Result<(), ControlError> {
        if windows.is_empty() {
            return Err(ControlError::EmptyMovementBatch);
        }

        validate_bounds(windows)?;
        let native_windows = resolve_handles(windows)?;
        restore_presentations(&native_windows);

        let window_count = i32::try_from(native_windows.len()).map_err(|_| {
            ControlError::MovementBatchTooLarge {
                count: native_windows.len(),
            }
        })?;

        // SAFETY: count is positive and fits the Win32 API's signed count.
        let mut position_info = unsafe { BeginDeferWindowPos(window_count) };
        if position_info.is_null() {
            return Err(ControlError::BatchOperationFailed {
                operation: "begin moving",
                source: io::Error::last_os_error(),
            });
        }

        for (window, movement, _) in &native_windows {
            let outer_bounds = compensate_for_invisible_frame(*window, movement.bounds);
            // SAFETY: every HWND was validated before the batch began. The
            // HDWP returned by each successful call owns the accumulated work.
            position_info = unsafe {
                DeferWindowPos(
                    position_info,
                    *window,
                    std::ptr::null_mut(),
                    outer_bounds.left,
                    outer_bounds.top,
                    outer_bounds.width,
                    outer_bounds.height,
                    SWP_NOACTIVATE | SWP_NOZORDER | SWP_SHOWWINDOW,
                )
            };
            if position_info.is_null() {
                return Err(ControlError::OperationFailed {
                    operation: "queue movement for",
                    handle: movement.handle.clone(),
                    source: io::Error::last_os_error(),
                });
            }
        }

        // SAFETY: position_info is the non-null handle returned by the last
        // DeferWindowPos call and has not been consumed yet.
        if unsafe { EndDeferWindowPos(position_info) } == 0 {
            return Err(ControlError::BatchOperationFailed {
                operation: "commit movements",
                source: io::Error::last_os_error(),
            });
        }

        Ok(())
    }
}

fn validate_bounds(windows: &[WindowMove]) -> Result<(), ControlError> {
    for movement in windows {
        if movement.bounds.width <= 0 || movement.bounds.height <= 0 {
            return Err(ControlError::InvalidBounds {
                width: movement.bounds.width,
                height: movement.bounds.height,
            });
        }
    }

    Ok(())
}

fn resolve_handles(
    windows: &[WindowMove],
) -> Result<Vec<(HWND, &WindowMove, WindowPresentation)>, ControlError> {
    windows
        .iter()
        .map(|movement| {
            let window = parse_live_handle(&movement.handle)?;
            // SAFETY: parse_live_handle confirmed this HWND is live and these
            // predicates neither retain nor mutate it.
            let presentation = unsafe {
                WindowPresentation::from_native_flags(IsIconic(window) != 0, IsZoomed(window) != 0)
            };
            Ok((window, movement, presentation))
        })
        .collect()
}

fn restore_presentations(windows: &[(HWND, &WindowMove, WindowPresentation)]) {
    for (window, _, presentation) in windows {
        if presentation.requires_restoration() {
            // ShowWindow reports prior visibility rather than failure. This
            // mode restores normal presentation without taking focus.
            // SAFETY: all HWND values were validated before this phase.
            unsafe { ShowWindow(*window, SW_SHOWNOACTIVATE) };
        }
    }
}

#[cfg(test)]
mod tests {
    use crate::catalog::WindowBounds;

    use super::*;

    #[test]
    fn rejects_an_empty_batch_before_allocating_native_state() {
        let result = Win32WindowBatchMover.move_windows(&[]);

        assert!(matches!(result, Err(ControlError::EmptyMovementBatch)));
    }

    #[test]
    fn validates_every_geometry_before_resolving_any_handle() {
        let movements = [
            WindowMove {
                handle: "not-a-handle".to_owned(),
                bounds: WindowBounds {
                    left: 0,
                    top: 0,
                    width: 800,
                    height: 600,
                },
            },
            WindowMove {
                handle: "also-not-a-handle".to_owned(),
                bounds: WindowBounds {
                    left: 800,
                    top: 0,
                    width: 0,
                    height: 600,
                },
            },
        ];

        let result = Win32WindowBatchMover.move_windows(&movements);

        assert!(matches!(result, Err(ControlError::InvalidBounds { .. })));
    }
}
