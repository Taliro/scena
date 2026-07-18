use std::io;
use std::sync::Arc;

use crate::catalog::{Win32WindowCatalog, WindowCatalog};
use crate::commands::{
    ActivateWindowCommandHandler, CommandDispatcher, CommandHandler, CommandProcessor,
    HealthCommandHandler, HideWindowCommandHandler, MoveWindowCommandHandler,
    MoveWindowsCommandHandler, SnapshotCommandHandler,
};
use crate::control::{
    Win32WindowActivator, Win32WindowBatchMover, Win32WindowMover, Win32WindowVisibility,
    WindowActivator, WindowBatchMover, WindowMover, WindowVisibility,
};
use crate::ipc::{NamedPipeListener, NamedPipeServer, PipeSession};
use crate::protocol::{JsonLineCodec, ProtocolCodec};
use crate::runtime::{ProcessDpiAwareness, Win32ProcessDpiAwareness};

pub const PIPE_NAME: &str = r"\\.\pipe\scena.agent.v1";

pub fn run() -> io::Result<()> {
    let dpi_awareness: Box<dyn ProcessDpiAwareness> = Box::new(Win32ProcessDpiAwareness);
    dpi_awareness.initialize()?;

    let catalog: Arc<dyn WindowCatalog> = Arc::new(Win32WindowCatalog);
    let activator: Arc<dyn WindowActivator> = Arc::new(Win32WindowActivator);
    let mover: Arc<dyn WindowMover> = Arc::new(Win32WindowMover);
    let batch_mover: Arc<dyn WindowBatchMover> = Arc::new(Win32WindowBatchMover);
    let visibility: Arc<dyn WindowVisibility> = Arc::new(Win32WindowVisibility);
    let handlers: Vec<Box<dyn CommandHandler>> = vec![
        Box::new(HealthCommandHandler),
        Box::new(SnapshotCommandHandler::new(catalog)),
        Box::new(ActivateWindowCommandHandler::new(activator)),
        Box::new(MoveWindowCommandHandler::new(mover)),
        Box::new(MoveWindowsCommandHandler::new(batch_mover)),
        Box::new(HideWindowCommandHandler::new(visibility)),
    ];

    let codec: Arc<dyn ProtocolCodec> = Arc::new(JsonLineCodec);
    let processor: Arc<dyn CommandProcessor> = Arc::new(CommandDispatcher::new(handlers));
    let session = PipeSession::new(codec, processor);
    let listener = NamedPipeListener::bind(PIPE_NAME)?;
    let server = NamedPipeServer::new(listener, session);

    eprintln!("Scena Agent ready on {PIPE_NAME}");
    server.run_forever()
}
