using Content.Shared._RMC14.Vehicle;
using Content.Shared.Actions;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Vehicle.Components;
using Robust.Shared.GameObjects;
using System.Numerics;

namespace Content.Server._RMC14.Vehicle;

/// <summary>Provides independently switchable night vision and expanded exterior view to APC crew.</summary>
public sealed partial class VehicleVinetaSystem : EntitySystem
{
    [Dependency] private VehicleTopologySystem _topology = default!;
    [Dependency] private SharedContentEyeSystem _eye = default!;
    [Dependency] private SharedActionsSystem _actions = default!;

    private float _refreshTimer;

    public override void Initialize()
    {
        SubscribeLocalEvent<VehicleVinetaControlComponent, VehicleVinetaToggleActionEvent>(OnToggle);
        SubscribeLocalEvent<VehicleVinetaControlComponent, ComponentShutdown>(OnControlShutdown);
    }

    public override void Update(float frameTime)
    {
        _refreshTimer -= frameTime;
        if (_refreshTimer > 0)
            return;
        _refreshTimer = 0.1f;

        var controls = EntityQueryEnumerator<VehicleVinetaControlComponent>();
        while (controls.MoveNext(out var uid, out var control))
        {
            if (!TryGetAvailableVehicle(uid, out var vehicle) || vehicle != control.Vehicle)
                RemComp<VehicleVinetaControlComponent>(uid);
        }

        var active = EntityQueryEnumerator<VehicleVinetaUserComponent>();
        while (active.MoveNext(out var uid, out var vineta))
        {
            if (TryGetAvailableVehicle(uid, out var vehicle) && IsOutside(uid, vehicle))
            {
                if (TryComp(uid, out ContentEyeComponent? eye) && eye.TargetZoom != Vector2.One * 1.4f)
                    _eye.SetZoom(uid, Vector2.One * 1.4f, ignoreLimits: true);
                continue;
            }

            _eye.SetZoom(uid, vineta.PreviousZoom, ignoreLimits: true);
            RemComp<VehicleVinetaUserComponent>(uid);
            _eye.UpdatePvsScale(uid);
        }

        var watching = EntityQueryEnumerator<VehicleWatchingComponent, ContentEyeComponent>();
        while (watching.MoveNext(out var uid, out _, out var eye))
        {
            if (!TryGetAvailableVehicle(uid, out var vehicle))
                continue;

            var control = EnsureComp<VehicleVinetaControlComponent>(uid);
            control.Vehicle = vehicle;
            if (control.Action is not { } action || TerminatingOrDeleted(action))
            {
                control.Action = _actions.AddAction(uid, "ActionVehicleVinetaNightVision");
                _actions.SetToggled(control.Action, control.NightVisionEnabled);
            }

            var outside = IsOutside(uid, vehicle);
            SetVision(uid, outside && control.NightVisionEnabled);
            if (!outside || HasComp<VehicleVinetaUserComponent>(uid))
                continue;

            var vineta = AddComp<VehicleVinetaUserComponent>(uid);
            vineta.PreviousZoom = eye.TargetZoom;
            // Expand the default view by approximately three tiles per side.
            _eye.SetZoom(uid, Vector2.One * 1.4f, ignoreLimits: true);
            _eye.UpdatePvsScale(uid);
        }
    }

    private void OnToggle(Entity<VehicleVinetaControlComponent> ent, ref VehicleVinetaToggleActionEvent args)
    {
        if (args.Handled || args.Performer != ent.Owner ||
            !TryGetAvailableVehicle(ent.Owner, out var vehicle) || vehicle != ent.Comp.Vehicle)
            return;

        args.Handled = true;
        ent.Comp.NightVisionEnabled = !ent.Comp.NightVisionEnabled;
        _actions.SetToggled(ent.Comp.Action, ent.Comp.NightVisionEnabled);
        SetVision(ent.Owner, ent.Comp.NightVisionEnabled && IsOutside(ent.Owner, vehicle));
    }

    private void OnControlShutdown(Entity<VehicleVinetaControlComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent.Owner))
            SetVision(ent.Owner, false);
        if (ent.Comp.Action is not { } action || TerminatingOrDeleted(action))
            return;

        _actions.RemoveAction(ent.Owner, action);
        QueueDel(action);
    }

    private void SetVision(EntityUid user, bool enabled)
    {
        if (enabled)
            EnsureComp<VehicleVinetaNightVisionComponent>(user);
        else
            RemComp<VehicleVinetaNightVisionComponent>(user);
    }

    private bool IsOutside(EntityUid user, EntityUid vehicle)
    {
        return TryComp(user, out EyeComponent? eye) && eye.Target == vehicle;
    }

    private bool TryGetAvailableVehicle(EntityUid user, out EntityUid vehicle)
    {
        vehicle = default;
        if (!TryComp(user, out VehicleWatchingComponent? watching) ||
            watching.Watching is not { } watched || TerminatingOrDeleted(watched) ||
            (!HasComp<VehicleOperatorComponent>(user) && !HasComp<VehicleWeaponsOperatorComponent>(user)))
            return false;

        if (TryComp(watched, out HardpointIntegrityComponent? hull) && hull.Integrity <= 0)
            return false;

        foreach (var slot in _topology.GetMountedSlots(watched))
        {
            if (slot.Item is { } item && HasComp<VehicleVinetaComponent>(item) &&
                TryComp(item, out HardpointIntegrityComponent? integrity) && integrity.Integrity > 0)
            {
                vehicle = watched;
                return true;
            }
        }

        return false;
    }
}
