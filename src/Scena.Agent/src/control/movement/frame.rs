use std::mem::size_of;

use windows_sys::Win32::Foundation::{HWND, RECT};
use windows_sys::Win32::Graphics::Dwm::{DWMWA_EXTENDED_FRAME_BOUNDS, DwmGetWindowAttribute};
use windows_sys::Win32::UI::WindowsAndMessaging::GetWindowRect;

use crate::catalog::WindowBounds;

const MAXIMUM_FRAME_INSET: i32 = 64;

pub(super) fn compensate_for_invisible_frame(
    window: HWND,
    visible_bounds: WindowBounds,
) -> WindowBounds {
    frame_insets(window)
        .map(|insets| insets.apply(visible_bounds))
        .unwrap_or(visible_bounds)
}

fn frame_insets(window: HWND) -> Option<FrameInsets> {
    let mut outer = RECT::default();
    let mut visible = RECT::default();
    // SAFETY: window is a validated live HWND and both RECT pointers remain
    // writable for the duration of their synchronous Win32 calls.
    if unsafe { GetWindowRect(window, &mut outer) } == 0 {
        return None;
    }

    // SAFETY: visible points to a correctly sized RECT and DWM does not retain
    // either the HWND or the output buffer.
    let result = unsafe {
        DwmGetWindowAttribute(
            window,
            DWMWA_EXTENDED_FRAME_BOUNDS as u32,
            std::ptr::from_mut(&mut visible).cast(),
            size_of::<RECT>() as u32,
        )
    };
    if result < 0 {
        return None;
    }

    FrameInsets::new(
        visible.left - outer.left,
        visible.top - outer.top,
        outer.right - visible.right,
        outer.bottom - visible.bottom,
    )
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
struct FrameInsets {
    left: i32,
    top: i32,
    right: i32,
    bottom: i32,
}

impl FrameInsets {
    fn new(left: i32, top: i32, right: i32, bottom: i32) -> Option<Self> {
        [left, top, right, bottom]
            .iter()
            .all(|inset| (0..=MAXIMUM_FRAME_INSET).contains(inset))
            .then_some(Self {
                left,
                top,
                right,
                bottom,
            })
    }

    fn apply(self, bounds: WindowBounds) -> WindowBounds {
        WindowBounds {
            left: bounds.left - self.left,
            top: bounds.top - self.top,
            width: bounds.width + self.left + self.right,
            height: bounds.height + self.top + self.bottom,
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn expands_outer_bounds_so_visible_frames_remain_contiguous() {
        let insets = FrameInsets::new(8, 0, 8, 8).expect("valid insets");

        let outer = insets.apply(WindowBounds {
            left: 960,
            top: 0,
            width: 960,
            height: 1040,
        });

        assert_eq!(
            outer,
            WindowBounds {
                left: 952,
                top: 0,
                width: 976,
                height: 1048,
            }
        );
    }

    #[test]
    fn rejects_metrics_that_cannot_be_invisible_resize_borders() {
        assert_eq!(FrameInsets::new(-1, 0, 8, 8), None);
        assert_eq!(FrameInsets::new(100, 0, 8, 8), None);
    }
}
