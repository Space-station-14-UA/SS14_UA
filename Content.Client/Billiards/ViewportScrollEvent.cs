using Robust.Client.UserInterface;

namespace Content.Client.Billiards
{

    public sealed class ViewportScrollEvent(float delta) : EntityEventArgs
    {
        public readonly float Delta = delta;
    }
}

namespace Content.Client.Viewport
{
    public sealed partial class ScalingViewport
    {
        protected override void MouseWheel(GUIMouseWheelEventArgs args)
        {
            base.MouseWheel(args);
            _entityManager.EventBus.RaiseEvent(EventSource.Local, new Content.Client.Billiards.ViewportScrollEvent(args.Delta.Y));
        }
    }
}
