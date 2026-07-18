use serde::Deserialize;

use crate::catalog::WindowBounds;
use crate::control::WindowMove;

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(tag = "type", rename_all = "snake_case")]
pub enum Command {
    Health,
    Snapshot,
    ActivateWindow {
        handle: String,
    },
    MoveWindow {
        handle: String,
        bounds: WindowBounds,
    },
    MoveWindows {
        windows: Vec<WindowMove>,
    },
    HideWindow {
        handle: String,
    },
    #[serde(other)]
    Unsupported,
}
