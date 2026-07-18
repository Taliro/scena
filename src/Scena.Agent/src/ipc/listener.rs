use std::ffi::OsStr;
use std::fs::File;
use std::io;
use std::os::windows::ffi::OsStrExt;
use std::os::windows::io::{FromRawHandle, OwnedHandle};
use std::ptr;

use windows_sys::Win32::Foundation::{ERROR_PIPE_CONNECTED, INVALID_HANDLE_VALUE};
use windows_sys::Win32::Storage::FileSystem::PIPE_ACCESS_DUPLEX;
use windows_sys::Win32::System::Pipes::{
    ConnectNamedPipe, CreateNamedPipeW, PIPE_READMODE_BYTE, PIPE_REJECT_REMOTE_CLIENTS,
    PIPE_TYPE_BYTE, PIPE_WAIT,
};

use super::connection::NamedPipeConnection;

const PIPE_BUFFER_SIZE: u32 = 64 * 1024;

pub struct NamedPipeListener {
    encoded_name: Vec<u16>,
}

impl NamedPipeListener {
    pub fn bind(name: &str) -> io::Result<Self> {
        if !name.starts_with(r"\\.\pipe\") || name.contains('\0') {
            return Err(io::Error::new(
                io::ErrorKind::InvalidInput,
                "a named pipe must use the local \\\\.\\pipe\\ namespace and contain no NUL",
            ));
        }

        let mut encoded_name: Vec<u16> = OsStr::new(name).encode_wide().collect();
        encoded_name.push(0);
        Ok(Self { encoded_name })
    }

    pub(super) fn accept(&self) -> io::Result<NamedPipeConnection> {
        // SAFETY: the UTF-16 name is NUL terminated, all scalar flags are valid,
        // and the null security descriptor requests Windows' default ACL.
        let raw_handle = unsafe {
            CreateNamedPipeW(
                self.encoded_name.as_ptr(),
                PIPE_ACCESS_DUPLEX,
                PIPE_TYPE_BYTE | PIPE_READMODE_BYTE | PIPE_WAIT | PIPE_REJECT_REMOTE_CLIENTS,
                1,
                PIPE_BUFFER_SIZE,
                PIPE_BUFFER_SIZE,
                0,
                ptr::null(),
            )
        };
        if raw_handle == INVALID_HANDLE_VALUE {
            return Err(io::Error::last_os_error());
        }

        // SAFETY: CreateNamedPipeW returned a unique owned Win32 handle. It is
        // transferred exactly once into OwnedHandle for deterministic closing.
        let owned_handle = unsafe { OwnedHandle::from_raw_handle(raw_handle as _) };

        // SAFETY: owned_handle is a live named-pipe server instance and null
        // OVERLAPPED selects synchronous connection semantics.
        let connected = unsafe { ConnectNamedPipe(raw_handle, ptr::null_mut()) };
        if connected == 0 {
            let error = io::Error::last_os_error();
            if error.raw_os_error() != Some(ERROR_PIPE_CONNECTED as i32) {
                return Err(error);
            }
        }

        Ok(NamedPipeConnection::new(File::from(owned_handle)))
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn refuses_a_non_local_pipe_name() {
        let error = NamedPipeListener::bind("scena.agent.v1").err().unwrap();

        assert_eq!(error.kind(), io::ErrorKind::InvalidInput);
    }
}
