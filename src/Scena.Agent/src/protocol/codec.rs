use thiserror::Error;

use super::{ProtocolCodec, RequestEnvelope, ResponseEnvelope};

pub struct JsonLineCodec;

impl ProtocolCodec for JsonLineCodec {
    fn decode_request(&self, frame: &[u8]) -> Result<RequestEnvelope, ProtocolCodecError> {
        let frame = without_line_ending(frame);
        if frame.iter().all(u8::is_ascii_whitespace) {
            return Err(ProtocolCodecError::EmptyFrame);
        }

        serde_json::from_slice(frame).map_err(ProtocolCodecError::InvalidJson)
    }

    fn encode_response(&self, response: &ResponseEnvelope) -> Result<Vec<u8>, ProtocolCodecError> {
        let mut encoded = serde_json::to_vec(response).map_err(ProtocolCodecError::InvalidJson)?;
        encoded.push(b'\n');
        Ok(encoded)
    }
}

fn without_line_ending(frame: &[u8]) -> &[u8] {
    let frame = frame.strip_suffix(b"\n").unwrap_or(frame);
    frame.strip_suffix(b"\r").unwrap_or(frame)
}

#[derive(Debug, Error)]
pub enum ProtocolCodecError {
    #[error("the JSONL frame is empty")]
    EmptyFrame,

    #[error("invalid protocol JSON: {0}")]
    InvalidJson(#[source] serde_json::Error),
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::catalog::WindowBounds;
    use crate::control::WindowMove;
    use crate::protocol::{Command, ResponsePayload};

    #[test]
    fn decodes_a_health_request_with_crlf() {
        let mut frame =
            br#"{"protocol":"scena.agent","version":1,"request_id":"r-1","command":{"type":"health"}}"#
                .to_vec();
        frame.extend_from_slice(b"\r\n");

        let request = JsonLineCodec.decode_request(&frame).unwrap();

        assert_eq!(request.request_id, "r-1");
        assert_eq!(request.command, Command::Health);
    }

    #[test]
    fn decodes_typed_window_movement_bounds() {
        let frame = br#"{"protocol":"scena.agent","version":1,"request_id":"r-3","command":{"type":"move_window","handle":"0x2A","bounds":{"left":10,"top":20,"width":800,"height":600}}}"#;

        let request = JsonLineCodec.decode_request(frame).unwrap();

        let Command::MoveWindow { handle, bounds } = request.command else {
            panic!("expected a move command");
        };
        assert_eq!(handle, "0x2A");
        assert_eq!(bounds.width, 800);
    }

    #[test]
    fn decodes_a_typed_window_movement_batch() {
        let frame = br#"{"protocol":"scena.agent","version":1,"request_id":"r-4","command":{"type":"move_windows","windows":[{"handle":"0x2A","bounds":{"left":10,"top":20,"width":800,"height":600}},{"handle":"0x2B","bounds":{"left":810,"top":20,"width":800,"height":600}}]}}"#;

        let request = JsonLineCodec.decode_request(frame).unwrap();

        let Command::MoveWindows { windows } = request.command else {
            panic!("expected a batch movement command");
        };
        assert_eq!(windows.len(), 2);
        assert_eq!(windows[0].handle, "0x2A");
        assert_eq!(windows[1].bounds.left, 810);
    }

    #[test]
    fn encodes_exactly_one_line() {
        let response = ResponseEnvelope::success(
            "r-2".to_owned(),
            ResponsePayload::Health {
                state: "ready".to_owned(),
                process_id: 42,
                protocol_version: 1,
            },
        );

        let encoded = JsonLineCodec.encode_response(&response).unwrap();

        assert_eq!(encoded.last(), Some(&b'\n'));
        assert_eq!(encoded.iter().filter(|byte| **byte == b'\n').count(), 1);
    }

    #[test]
    fn encodes_one_typed_response_for_the_whole_movement_batch() {
        let response = ResponseEnvelope::success(
            "r-5".to_owned(),
            ResponsePayload::WindowsMoved {
                movements: vec![WindowMove {
                    handle: "0x2A".to_owned(),
                    bounds: WindowBounds {
                        left: 10,
                        top: 20,
                        width: 800,
                        height: 600,
                    },
                }],
            },
        );

        let encoded = JsonLineCodec.encode_response(&response).unwrap();
        let decoded: serde_json::Value = serde_json::from_slice(&encoded).unwrap();

        assert_eq!(decoded["payload"]["type"], "windows_moved");
        assert_eq!(decoded["payload"]["movements"][0]["handle"], "0x2A");
        assert_eq!(encoded.iter().filter(|byte| **byte == b'\n').count(), 1);
    }

    #[test]
    fn rejects_an_empty_frame() {
        let error = JsonLineCodec.decode_request(b" \r\n").unwrap_err();

        assert!(matches!(error, ProtocolCodecError::EmptyFrame));
    }
}
