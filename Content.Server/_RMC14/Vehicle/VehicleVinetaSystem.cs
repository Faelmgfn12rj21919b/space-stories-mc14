using Content.Shared._RMC14.Vehicle;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Vehicle.Components;
using Robust.Shared.GameObjects;
using System.Numerics;

namespace Content.Server._RMC14.Vehicle;

/// <summary>Applies Vineta only to seated crew viewing the exterior of an intact APC.</summary>
public sealed partial class VehicleVinetaSystem : EntitySystem
{
    [Dependency] private VehicleTopologySystem _topology = default!;
    [Dependency] private SharedContentEyeSystem _eye = default!;

    private float _refreshTimer;

    public override void Update(float frameTime)
    {
        _refreshTimer -= frameTime;
        if (_refreshTimer > 0)
            return;
        _refreshTimer = 0.1f;

        var active = EntityQueryEnumerator<VehicleVinetaUserComponent>();
        while (active.MoveNext(out var uid, out var vineta))
        {
            if (CanUse(uid))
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
            if (HasComp<VehicleVinetaUserComponent>(uid) || !CanUse(uid))
                continue;
            var vineta = AddComp<VehicleVinetaUserComponent>(uid);
            vineta.PreviousZoom = eye.TargetZoom;
            // Default view spans about 15 tiles; +3 tiles on either side is a 1.4x view.
            _eye.SetZoom(uid, Vector2.One * 1.4f, ignoreLimits: true);
            _eye.UpdatePvsScale(uid);
        }
    }

    private bool CanUse(EntityUid user)
    {
        if (!TryComp(user, out VehicleWatchingComponent? watching) ||
            watching.Watching is not { } vehicle || TerminatingOrDeleted(vehicle) ||
            !TryComp(user, out EyeComponent? eye) || eye.Target != vehicle ||
            (!HasComp<VehicleOperatorComponent>(user) && !HasComp<VehicleWeaponsOperatorComponent>(user)))
            return false;

        if (TryComp(vehicle, out HardpointIntegrityComponent? hull) && hull.Integrity <= 0)
            return false;

        foreach (var slot in _topology.GetMountedSlots(vehicle))
        {
            if (slot.Item is { } item && HasComp<VehicleVinetaComponent>(item) &&
                TryComp(item, out HardpointIntegrityComponent? integrity) && integrity.Integrity > 0)
                return true;
        }

        return false;
    }
}
