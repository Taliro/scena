use std::sync::Arc;

use crate::catalog::WindowCatalog;
use crate::protocol::{Command, ResponsePayload};

use super::{CommandFailure, CommandHandler};

pub struct SnapshotCommandHandler {
    catalog: Arc<dyn WindowCatalog>,
}

impl SnapshotCommandHandler {
    pub fn new(catalog: Arc<dyn WindowCatalog>) -> Self {
        Self { catalog }
    }
}

impl CommandHandler for SnapshotCommandHandler {
    fn supports(&self, command: &Command) -> bool {
        command == &Command::Snapshot
    }

    fn execute(&self, _command: &Command) -> Result<ResponsePayload, CommandFailure> {
        let snapshot = self
            .catalog
            .snapshot()
            .map_err(|error| CommandFailure::new("snapshot_failed", error.to_string()))?;

        Ok(ResponsePayload::Snapshot {
            captured_at_unix_ms: snapshot.captured_at_unix_ms,
            monitors: snapshot.monitors,
            windows: snapshot.windows,
        })
    }
}

#[cfg(test)]
mod tests {
    use crate::catalog::{
        CatalogError, DesktopSnapshot, MonitorSnapshot, WindowBounds, WindowCatalog, WindowSnapshot,
    };

    use super::*;

    struct StubCatalog;

    impl WindowCatalog for StubCatalog {
        fn snapshot(&self) -> Result<DesktopSnapshot, CatalogError> {
            Ok(DesktopSnapshot {
                captured_at_unix_ms: 123,
                monitors: vec![MonitorSnapshot {
                    id: "0x1".to_owned(),
                    device_name: "DISPLAY1".to_owned(),
                    bounds: WindowBounds {
                        left: -1920,
                        top: 0,
                        width: 1920,
                        height: 1080,
                    },
                    work_area: WindowBounds {
                        left: -1920,
                        top: 0,
                        width: 1920,
                        height: 1040,
                    },
                    is_primary: true,
                }],
                windows: vec![WindowSnapshot {
                    handle: "0x2A".to_owned(),
                    process_id: 7,
                    executable_path: "C:\\Tools\\editor.exe".to_owned(),
                    title: "Editor".to_owned(),
                    class_name: "TestWindow".to_owned(),
                    bounds: WindowBounds {
                        left: 10,
                        top: 20,
                        width: 800,
                        height: 600,
                    },
                    is_visible: true,
                }],
            })
        }
    }

    #[test]
    fn maps_the_catalog_snapshot_to_the_protocol() {
        let handler = SnapshotCommandHandler::new(Arc::new(StubCatalog));

        let payload = handler.execute(&Command::Snapshot).unwrap();

        let ResponsePayload::Snapshot {
            captured_at_unix_ms,
            monitors,
            windows,
        } = payload
        else {
            panic!("expected snapshot payload");
        };
        assert_eq!(captured_at_unix_ms, 123);
        assert_eq!(monitors[0].work_area.height, 1040);
        assert_eq!(windows[0].title, "Editor");
    }
}
