#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(super) enum WindowPresentation {
    Normal,
    Minimized,
    Maximized,
}

impl WindowPresentation {
    pub(super) fn from_native_flags(is_iconic: bool, is_zoomed: bool) -> Self {
        if is_iconic {
            Self::Minimized
        } else if is_zoomed {
            Self::Maximized
        } else {
            Self::Normal
        }
    }

    pub(super) fn requires_restoration(self) -> bool {
        self != Self::Normal
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn normal_windows_do_not_require_restoration() {
        let state = WindowPresentation::from_native_flags(false, false);

        assert_eq!(state, WindowPresentation::Normal);
        assert!(!state.requires_restoration());
    }

    #[test]
    fn minimized_and_maximized_windows_require_restoration() {
        assert!(WindowPresentation::from_native_flags(true, false).requires_restoration());
        assert!(WindowPresentation::from_native_flags(false, true).requires_restoration());
    }

    #[test]
    fn iconic_state_takes_precedence_over_zoomed_state() {
        assert_eq!(
            WindowPresentation::from_native_flags(true, true),
            WindowPresentation::Minimized
        );
    }
}
