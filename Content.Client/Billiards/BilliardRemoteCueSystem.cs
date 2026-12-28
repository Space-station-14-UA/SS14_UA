using System;
using System.Collections.Generic;
using System.Numerics;
using Content.Shared.Billiards;
using Content.Shared.Hands.EntitySystems;
using Robust.Client.Graphics;
using Robust.Shared.Enums;

namespace Content.Client.Billiards;

public sealed partial class BilliardRemoteCueSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedHandsSystem _hands = default!;

    private sealed class RemoteCue
    {
        public EntityUid Ball;
        public CueNetState State;
        public float Time;
        public float Gap = 0.06f;
        public float StrikeFrom;
        public Vector2 BallPos;
        public Vector2 Dir;

        public float Power;
    }

    private readonly Dictionary<EntityUid, RemoteCue> _cues = new();
    private readonly List<EntityUid> _expired = new();
    private RemoteCueOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<BilliardCueAimEvent>(OnAim);
        _overlay = new RemoteCueOverlay(this);
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
    }

    private void OnAim(BilliardCueAimEvent ev)
    {
        if (!TryGetEntity(ev.User, out var user))
            return;

        if (ev.State == CueNetState.None || !TryGetEntity(ev.Ball, out var ball))
        {
            _cues.Remove(user.Value);
            return;
        }

        var previousGap = _cues.TryGetValue(user.Value, out var old) ? old.Gap : 0.06f + 0.22f * ev.Power;

        _cues[user.Value] = new RemoteCue
        {
            Ball = ball.Value,
            State = ev.State,
            Gap = previousGap,
            StrikeFrom = previousGap,
            Power = ev.Power
        };
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        _expired.Clear();

        foreach (var (user, cue) in _cues)
        {
            cue.Time += frameTime;

            if (!Exists(user) || !Exists(cue.Ball)
                || !HasComp<BilliardCueComponent>(_hands.GetActiveItem(user))
                || cue.State == CueNetState.Striking && cue.Time > 0.25f)
            {
                _expired.Add(user);
                continue;
            }

            // Після дотику кий завмирає і не летить за кулею
            if (cue.State == CueNetState.Striking && cue.Time > 0.1f)
                continue;

            var to = _transform.GetWorldPosition(cue.Ball);
            var diff = to - _transform.GetWorldPosition(user);
            if (diff.LengthSquared() < 0.001f)
                continue;

            cue.BallPos = to;
            cue.Dir = Vector2.Normalize(diff);

            if (cue.State == CueNetState.Charging)
            {
                cue.Gap = 0.06f + 0.22f * cue.Power;
            }
            else
            {
                var t = cue.Time / 0.1f;
                cue.Gap = cue.StrikeFrom + (0.035f - cue.StrikeFrom) * t * t;
            }
        }

        foreach (var user in _expired)
        {
            _cues.Remove(user);
        }
    }

    private sealed class RemoteCueOverlay(BilliardRemoteCueSystem system) : Overlay
    {
        public override OverlaySpace Space => OverlaySpace.WorldSpace;

        protected override void Draw(in OverlayDrawArgs args)
        {
            foreach (var (user, cue) in system._cues)
            {
                if (cue.Dir != Vector2.Zero && system.Transform(user).MapID == args.MapId)
                    BilliardAimOverlay.DrawCue(args.WorldHandle, cue.BallPos, cue.Dir, cue.Gap);
            }
        }
    }
}
