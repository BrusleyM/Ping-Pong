using UnityEngine;

namespace PingPong.Gameplay
{
    public enum Hand { None, Left, Right }

    /// <summary>Player commands, raised as they happen (no polling). Implementations map devices to these actions.</summary>
    public interface IPlayerCommands
    {
        /// <summary>The grab button on that hand went down.</summary>
        event System.Action<Hand> GrabPerformed;
        /// <summary>The menu button went down.</summary>
        event System.Action MenuPerformed;
        event System.Action<Hand> ConfirmPerformed;
    }

    public enum InputMode { Controllers, Hands }

    public interface IInputMode
    {
        InputMode Current { get; }
        event System.Action<InputMode> Changed;
    }

    /// <summary>A hand gesture that asks for the menu (the hand-tracking counterpart of the controller menu button).</summary>
    public interface IMenuGesture
    {
        event System.Action Performed;
    }

    public interface IHeadTracking
    {
        bool IsTracked { get; }
        float EyeHeight { get; }
        event System.Action Acquired;
        event System.Action Recentered;
        event System.Action PoseUpdated;
    }

    /// <summary>Vibration on one controller.</summary>
    public interface IHaptics
    {
        /// <param name="amplitude">0-1.</param>
        /// <param name="seconds">Pulse length.</param>
        void Pulse(float amplitude, float seconds);
    }

    /// <summary>Switches between the virtual room and the headset's camera view of the real room.</summary>
    public interface IPassthrough
    {
        bool IsOn { get; }
        void Set(bool on);
    }

    public enum RoomAlignmentStatus { Idle, Working, Aligned, Failed }

    public interface IRoomAlignment
    {
        event System.Action<RoomAlignmentStatus, string> Changed;
        void Share();
        void Find();
        void Stop();
    }

    /// <summary>Decides which collisions end a rally (floor, walls) and which are ignored (hands, paddles).</summary>
    public interface IBallContactFilter
    {
        bool IsDeadBallSurface(Collider collider);
    }

    public static class SeamExtensions
    {
        public static void Toggle(this IPassthrough passthrough) => passthrough.Set(!passthrough.IsOn);
    }

    /// <summary>
    /// A serialized reference to a component that implements interface T. Unity can't serialize
    /// interface fields, so the component is stored and resolved to T on use.
    /// </summary>
    [System.Serializable]
    public struct Seam<T> where T : class
    {
        [SerializeField] Component _component;

        public Seam(Component component) => _component = component;

        /// <summary>The implementation, or null if unassigned, destroyed or of the wrong type.</summary>
        public T Value => _component != null ? _component as T : null;

        public bool IsAssigned => Value != null;

        /// <summary>For OnValidate: a message if a component is assigned that doesn't implement T.</summary>
        public string Validate(string fieldName) =>
            _component != null && !(_component is T) ? $"{fieldName}: {_component.GetType().Name} does not implement {typeof(T).Name}." : null;
    }
}
