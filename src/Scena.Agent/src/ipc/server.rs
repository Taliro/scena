use std::io;

use super::{NamedPipeListener, PipeSession};

pub struct NamedPipeServer {
    listener: NamedPipeListener,
    session: PipeSession,
}

impl NamedPipeServer {
    pub fn new(listener: NamedPipeListener, session: PipeSession) -> Self {
        Self { listener, session }
    }

    pub fn run_forever(&self) -> io::Result<()> {
        loop {
            let connection = self.listener.accept()?;
            if let Err(error) = self.session.serve(connection) {
                eprintln!("Scena Agent client session ended with an error: {error}");
            }
        }
    }
}
