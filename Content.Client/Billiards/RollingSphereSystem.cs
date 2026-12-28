using System.Collections.Generic;
using System.Numerics;
using Content.Shared.Billiards;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.GameObjects;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Client.Billiards;

public sealed partial class RollingSphereSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IEyeManager _eye = default!;

    private sealed class SphereState
    {
        public Quaternion Rotation = Quaternion.Identity;
        public Vector2 LastPosition;
        public Color BallColor = Color.White;
        public ShaderInstance Shader = default!;
    }

    private readonly Dictionary<EntityUid, SphereState> _states = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RollingSphereComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<RollingSphereComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(EntityUid uid, RollingSphereComponent comp, ComponentStartup args)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite))
            return;

        var shader = _proto.Index<ShaderPrototype>("SphereRoll").InstanceUnique();

        if (_sprite.LayerMapTryGet((uid, sprite), BilliardVisualLayers.Base, out var baseIdx, false)
            && _sprite.TryGetLayer((uid, sprite), baseIdx, out var baseLayer, false))
        {
            baseLayer.Shader = shader;
        }

        _states[uid] = new SphereState
        {
            Shader = shader,
            LastPosition = _transform.GetWorldPosition(uid)
        };
    }

    private void OnShutdown(EntityUid uid, RollingSphereComponent comp, ComponentShutdown args)
    {
        _states.Remove(uid);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var query = EntityQueryEnumerator<RollingSphereComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var sphere, out var sprite))
        {
            if (!_states.TryGetValue(uid, out var state))
                continue;

            UpdateRotation(uid, sphere, state);
            var isStripe = UpdateLayers((uid, sprite), state);

            state.Shader.SetParameter("rotQuat", new Vector4(
                state.Rotation.X,
                state.Rotation.Y,
                state.Rotation.Z,
                state.Rotation.W));

            state.Shader.SetParameter("lightDir", new Vector3(-0.4f, 0.5f, 0.8f));
            state.Shader.SetParameter("ballColor", state.BallColor);
            state.Shader.SetParameter("isStripe", isStripe ? 1.0f : 0.0f);
        }
    }

    private void UpdateRotation(EntityUid uid, RollingSphereComponent sphere, SphereState state)
    {
        var currentPos = _transform.GetWorldPosition(uid);
        var delta = currentPos - state.LastPosition;
        state.LastPosition = currentPos;

        var dist = delta.Length();
        if (dist <= 0.0001f)
            return;

        // Переводимо напрямок руху зі світових координат в екранні
        var screenDelta = _eye.CurrentEye.Rotation.RotateVec(delta);

        var axis = Vector3.Normalize(new Vector3(-screenDelta.Y, screenDelta.X, 0f));
        var angle = dist / sphere.Radius;

        var stepRot = Quaternion.CreateFromAxisAngle(axis, angle);
        state.Rotation = Quaternion.Normalize(stepRot * state.Rotation);
    }

    /// <summary>
    /// Забирає колір кулі з базового шару, ховає шар смуги і повертає, чи куля смугаста.
    /// </summary>
    private bool UpdateLayers(Entity<SpriteComponent> ent, SphereState state)
    {
        var sprite = ent.AsNullable();

        if (_sprite.LayerMapTryGet(sprite, BilliardVisualLayers.Base, out var baseIdx, false)
            && _sprite.TryGetLayer(sprite, baseIdx, out var baseLayer, false)
            && baseLayer.Color != Color.White)
        {
            // Колір передаємо лише в шейдер, щоб рушій не помножив його вдруге
            state.BallColor = baseLayer.Color;
            _sprite.LayerSetColor(sprite, baseIdx, Color.White);
        }

        if (!_sprite.LayerMapTryGet(sprite, BilliardVisualLayers.Stripe, out var stripeIdx, false)
            || !_sprite.TryGetLayer(sprite, stripeIdx, out var stripeLayer, false))
        {
            return false;
        }

        // Прозорий, але Visible не чіпаємо: це ознака смугастої кулі
        _sprite.LayerSetColor(sprite, stripeIdx, Color.Transparent);
        return stripeLayer.Visible;
    }
}
