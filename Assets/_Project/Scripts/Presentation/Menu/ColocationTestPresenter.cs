using Framework;
using PingPong.Core;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class ColocationTestPresenter : MonoBehaviour
    {
        private const string Instructions = "One headset presses Share, then the other presses Find.";

        [SerializeField] private MenuScreenSwitcher _switcher;
        [SerializeField] private Seam<IRoomAlignment> _alignment;
        [SerializeField] private Seam<IPassthrough> _passthrough;
        [SerializeField] private PopButton _share;
        [SerializeField] private PopButton _find;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private EyeHeightPlacer _placer;

        private bool _open;

        private void OnValidate()
        {
            Validation.Seam(_alignment, nameof(_alignment), this);
            Validation.Seam(_passthrough, nameof(_passthrough), this);
        }

        private void Awake()
        {
            _share.Activated += () => _alignment.Value?.Share();
            _find.Activated += () => _alignment.Value?.Find();
            _switcher.Entered += OnScreen;
            if (_alignment.Value != null)
            {
                _alignment.Value.Changed += OnAlignment;
            }
        }

        private void OnDestroy()
        {
            _switcher.Entered -= OnScreen;
            if (_alignment.Value != null)
            {
                _alignment.Value.Changed -= OnAlignment;
            }
        }

        private void OnScreen(MenuScreen screen)
        {
            var open = screen == MenuScreen.ColocationTest;
            if (open == _open)
            {
                return;
            }

            _open = open;
            _passthrough.Value?.Set(open);
            if (!open)
            {
                _alignment.Value?.Stop();
            }

            ShowIdle();
        }

        private void OnAlignment(RoomAlignmentStatus status, string message)
        {
            if (status == RoomAlignmentStatus.Idle)
            {
                ShowIdle();
            }
            else
            {
                _status.text = message;
                LockButtons(status == RoomAlignmentStatus.Working);
            }

            if (status == RoomAlignmentStatus.Aligned || status == RoomAlignmentStatus.Idle)
            {
                _placer.Place();
            }
        }

        private void ShowIdle()
        {
            _status.text = Instructions;
            LockButtons(false);
        }

        private void LockButtons(bool locked)
        {
            _share.Locked = locked;
            _find.Locked = locked;
        }
    }
}
