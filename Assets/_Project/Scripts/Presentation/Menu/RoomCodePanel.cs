using System;
using PingPong.Core;
using TMPro;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class RoomCodePanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text _slots;
        [SerializeField] private PopButton[] _digitKeys;
        [SerializeField] private PopButton _erase;
        [SerializeField] private PopButton _join;

        private readonly RoomCodeEntry _entry = new RoomCodeEntry();

        public event Action<string> Submitted;

        private void Awake()
        {
            for (var i = 0; i < _digitKeys.Length; i++)
            {
                var digit = i;
                _digitKeys[i].Activated += () => Change(() => _entry.Type(digit));
            }

            _erase.Activated += () => Change(_entry.Erase);
            _join.Activated += () => Submitted?.Invoke(_entry.Digits);
        }

        public void Clear()
        {
            Change(_entry.Clear);
        }

        private void Change(Action edit)
        {
            edit();
            _slots.text = MenuText.CodeSlots(_entry.Digits);
            _join.Locked = !_entry.IsComplete;
        }
    }
}
