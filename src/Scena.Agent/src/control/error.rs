use std::io;

use thiserror::Error;

#[derive(Debug, Error)]
pub enum ControlError {
    #[error("'{0}' is not a valid window handle")]
    InvalidHandle(String),

    #[error("window '{0}' no longer exists")]
    WindowNotFound(String),

    #[error("window bounds must have a positive size, got {width}x{height}")]
    InvalidBounds { width: i32, height: i32 },

    #[error("a window movement batch must contain at least one entry")]
    EmptyMovementBatch,

    #[error("a window movement batch cannot contain {count} entries")]
    MovementBatchTooLarge { count: usize },

    #[error("Windows refused to give the foreground to '{0}'")]
    ForegroundDenied(String),

    #[error("Windows could not {operation} window '{handle}': {source}")]
    OperationFailed {
        operation: &'static str,
        handle: String,
        #[source]
        source: io::Error,
    },

    #[error("Windows could not {operation} the window batch: {source}")]
    BatchOperationFailed {
        operation: &'static str,
        #[source]
        source: io::Error,
    },
}
