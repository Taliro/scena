mod codec;
mod port;
mod request;
mod response;

pub use codec::{JsonLineCodec, ProtocolCodecError};
pub use port::ProtocolCodec;
pub use request::{Command, RequestEnvelope};
pub use response::{ErrorBody, ResponseEnvelope, ResponseOutcome, ResponsePayload};

pub const PROTOCOL_NAME: &str = "scena.agent";
pub const PROTOCOL_VERSION: u16 = 1;
