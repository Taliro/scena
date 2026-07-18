use std::fs::File;
use std::os::windows::io::AsRawHandle;

use windows_sys::Win32::System::Pipes::DisconnectNamedPipe;

pub struct NamedPipeConnection {
    file: File,
}

impl NamedPipeConnection {
    pub(super) fn new(file: File) -> Self {
        Self { file }
    }

    pub(super) fn file_mut(&mut self) -> &mut File {
        &mut self.file
    }
}

impl Drop for NamedPipeConnection {
    fn drop(&mut self) {
        // SAFETY: the File exclusively owns a connected named-pipe handle and
        // remains alive until after this call. File closes it immediately after.
        unsafe {
            DisconnectNamedPipe(self.file.as_raw_handle() as _);
        }
    }
}
