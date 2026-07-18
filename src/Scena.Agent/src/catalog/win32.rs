use std::io;
use std::time::{SystemTime, UNIX_EPOCH};

use windows_sys::Win32::Foundation::{CloseHandle, HWND, LPARAM, RECT};
use windows_sys::Win32::Graphics::Gdi::{
    EnumDisplayMonitors, GetMonitorInfoW, HDC, HMONITOR, MONITORINFO, MONITORINFOEXW,
};
use windows_sys::Win32::System::Threading::{
    OpenProcess, PROCESS_QUERY_LIMITED_INFORMATION, QueryFullProcessImageNameW,
};
use windows_sys::Win32::UI::WindowsAndMessaging::{
    EnumWindows, GetClassNameW, GetWindowRect, GetWindowTextLengthW, GetWindowTextW,
    GetWindowThreadProcessId, IsWindowVisible,
};
use windows_sys::core::BOOL;

use super::{
    CatalogError, DesktopSnapshot, MonitorSnapshot, WindowBounds, WindowCatalog, WindowSnapshot,
};

pub struct Win32WindowCatalog;

impl WindowCatalog for Win32WindowCatalog {
    fn snapshot(&self) -> Result<DesktopSnapshot, CatalogError> {
        let mut monitors: Vec<MonitorSnapshot> = Vec::new();
        let monitor_context = (&mut monitors as *mut Vec<MonitorSnapshot>) as LPARAM;

        // SAFETY: monitor_context points to monitors for the complete
        // synchronous enumeration. The callback never retains the pointer.
        let monitors_succeeded = unsafe {
            EnumDisplayMonitors(
                std::ptr::null_mut(),
                std::ptr::null(),
                Some(collect_monitor),
                monitor_context,
            )
        };
        if monitors_succeeded == 0 {
            return Err(CatalogError::Win32(io::Error::last_os_error()));
        }

        let mut windows: Vec<WindowSnapshot> = Vec::new();
        let context = (&mut windows as *mut Vec<WindowSnapshot>) as LPARAM;

        // SAFETY: context points to windows for the complete synchronous
        // EnumWindows call. The callback never retains the pointer.
        let succeeded = unsafe { EnumWindows(Some(collect_window), context) };
        if succeeded == 0 {
            return Err(CatalogError::Win32(io::Error::last_os_error()));
        }

        windows.sort_unstable_by(|left, right| {
            left.process_id
                .cmp(&right.process_id)
                .then_with(|| left.title.cmp(&right.title))
        });
        monitors.sort_unstable_by(|left, right| {
            right
                .is_primary
                .cmp(&left.is_primary)
                .then_with(|| left.bounds.left.cmp(&right.bounds.left))
                .then_with(|| left.bounds.top.cmp(&right.bounds.top))
        });

        Ok(DesktopSnapshot {
            captured_at_unix_ms: unix_timestamp_ms()?,
            monitors,
            windows,
        })
    }
}

unsafe extern "system" fn collect_monitor(
    monitor: HMONITOR,
    _device_context: HDC,
    _rectangle: *mut RECT,
    context: LPARAM,
) -> BOOL {
    // SAFETY: the pointer is created by snapshot, remains valid during this
    // callback, and EnumDisplayMonitors invokes it synchronously.
    let monitors = unsafe { &mut *(context as *mut Vec<MonitorSnapshot>) };

    if let Some(snapshot) = capture_monitor(monitor) {
        monitors.push(snapshot);
    }

    1
}

fn capture_monitor(monitor: HMONITOR) -> Option<MonitorSnapshot> {
    let mut information = MONITORINFOEXW::default();
    information.monitorInfo.cbSize = std::mem::size_of::<MONITORINFOEXW>() as u32;
    let information_pointer = std::ptr::from_mut(&mut information).cast::<MONITORINFO>();

    // SAFETY: monitor is supplied by EnumDisplayMonitors and information has
    // the size Win32 requires for MONITORINFOEXW. The cast points at the
    // complete extended structure, whose first field is MONITORINFO.
    if unsafe { GetMonitorInfoW(monitor, information_pointer) } == 0 {
        return None;
    }

    let device_length = information
        .szDevice
        .iter()
        .position(|character| *character == 0)
        .unwrap_or(information.szDevice.len());

    Some(MonitorSnapshot {
        id: format!("0x{:X}", monitor as usize),
        device_name: String::from_utf16_lossy(&information.szDevice[..device_length]),
        bounds: bounds_from_rectangle(&information.monitorInfo.rcMonitor),
        work_area: bounds_from_rectangle(&information.monitorInfo.rcWork),
        is_primary: information.monitorInfo.dwFlags & 1 != 0,
    })
}

unsafe extern "system" fn collect_window(window: HWND, context: LPARAM) -> BOOL {
    // SAFETY: the pointer is created by snapshot, remains valid during this
    // callback, and EnumWindows invokes callbacks serially on this thread.
    let windows = unsafe { &mut *(context as *mut Vec<WindowSnapshot>) };

    if let Some(snapshot) = capture_window(window) {
        windows.push(snapshot);
    }

    1
}

fn capture_window(window: HWND) -> Option<WindowSnapshot> {
    // SAFETY: EnumWindows supplied a valid top-level HWND. Win32 owns it for
    // the duration of each individual call and all output buffers are valid.
    let is_visible = unsafe { IsWindowVisible(window) } != 0;

    // A zero length is either an untitled window or a transient Win32 error;
    // neither should invalidate the complete desktop snapshot.
    let title_length = unsafe { GetWindowTextLengthW(window) };
    if title_length <= 0 {
        return None;
    }

    let mut title_buffer = vec![0_u16; title_length as usize + 1];
    let copied =
        unsafe { GetWindowTextW(window, title_buffer.as_mut_ptr(), title_buffer.len() as i32) };
    if copied <= 0 {
        return None;
    }

    let mut rectangle = RECT {
        left: 0,
        top: 0,
        right: 0,
        bottom: 0,
    };
    if unsafe { GetWindowRect(window, &mut rectangle) } == 0 {
        return None;
    }

    let mut process_id = 0;
    unsafe { GetWindowThreadProcessId(window, &mut process_id) };

    Some(WindowSnapshot {
        handle: format!("0x{:X}", window as usize),
        process_id,
        executable_path: read_executable_path(process_id),
        title: String::from_utf16_lossy(&title_buffer[..copied as usize]),
        class_name: read_class_name(window),
        bounds: bounds_from_rectangle(&rectangle),
        is_visible,
    })
}

fn bounds_from_rectangle(rectangle: &RECT) -> WindowBounds {
    WindowBounds {
        left: rectangle.left,
        top: rectangle.top,
        width: rectangle.right.saturating_sub(rectangle.left),
        height: rectangle.bottom.saturating_sub(rectangle.top),
    }
}

fn read_executable_path(process_id: u32) -> String {
    // SAFETY: OpenProcess receives a PID reported by Win32. The returned
    // handle is checked and always closed before this function returns.
    let process = unsafe { OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, 0, process_id) };
    if process.is_null() {
        return String::new();
    }

    let mut buffer = vec![0_u16; 32_768];
    let mut length = buffer.len() as u32;
    // SAFETY: process is a valid owned handle and the UTF-16 buffer exposes
    // the exact writable capacity passed through length.
    let succeeded =
        unsafe { QueryFullProcessImageNameW(process, 0, buffer.as_mut_ptr(), &mut length) };
    // SAFETY: process was opened successfully above and is closed once.
    unsafe { CloseHandle(process) };

    if succeeded == 0 {
        String::new()
    } else {
        String::from_utf16_lossy(&buffer[..length as usize])
    }
}

fn read_class_name(window: HWND) -> String {
    const MAX_CLASS_NAME_LENGTH: usize = 256;
    let mut buffer = [0_u16; MAX_CLASS_NAME_LENGTH];
    // SAFETY: window comes from EnumWindows and buffer is writable for the
    // exact capacity passed to Win32.
    let copied = unsafe { GetClassNameW(window, buffer.as_mut_ptr(), buffer.len() as i32) };

    if copied <= 0 {
        String::new()
    } else {
        String::from_utf16_lossy(&buffer[..copied as usize])
    }
}

fn unix_timestamp_ms() -> Result<u64, CatalogError> {
    let duration = SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map_err(|_| CatalogError::InvalidSystemClock)?;

    Ok(duration.as_millis().try_into().unwrap_or(u64::MAX))
}
