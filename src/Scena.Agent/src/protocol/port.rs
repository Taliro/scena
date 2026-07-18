use super::{ProtocolCodecError, RequestEnvelope, ResponseEnvelope};

pub trait ProtocolCodec: Send + Sync {
    fn decode_request(&self, frame: &[u8]) -> Result<RequestEnvelope, ProtocolCodecError>;

    fn encode_response(&self, response: &ResponseEnvelope) -> Result<Vec<u8>, ProtocolCodecError>;
}
