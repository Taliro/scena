use serde::{Deserialize, Serialize};

use crate::catalog::{MonitorSnapshot, WindowBounds, WindowSnapshot};
use crate::control::WindowMove;

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(tag = "type", rename_all = "snake_case")]
pub enum ResponsePayload {
    Health {
        state: String,
        process_id: u32,
        protocol_version: u16,
    },
    Snapshot {
        captured_at_unix_ms: u64,
        monitors: Vec<MonitorSnapshot>,
        windows: Vec<WindowSnapshot>,
    },
    Activated {
        handle: String,
        previous_handle: Option<String>,
    },
    Moved {
        handle: String,
        bounds: WindowBounds,
    },
    WindowsMoved {
        movements: Vec<WindowMove>,
    },
    Hidden {
        handle: String,
    },
}
