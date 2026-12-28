using System;
using Content.Shared.Chemistry.Components;
using Robust.Shared.Serialization;
using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._RMC14.Vehicle;

[RegisterComponent]
public sealed partial class VehicleVinetaComponent : Component;

[RegisterComponent, NetworkedComponent]
public sealed partial class VehicleVinetaUserComponent : Component
{
    // Server-only restore point; the marker itself drives the expanded PVS.
    public Vector2 PreviousZoom;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class VehicleVinetaNightVisionComponent : Component;

[RegisterComponent]
public sealed partial class VehicleVinetaControlComponent : Component
{
    public EntityUid Vehicle;
    public EntityUid? Action;
    public bool NightVisionEnabled = true;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class VehicleFlamerNozzleComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Enabled;
}

[RegisterComponent, NetworkedComponent]
public sealed partial class VehicleKitezhTankComponent : Component;

[Serializable, NetSerializable]
public enum VehicleKitezhFuelVisuals : byte
{
    Fuel
}

[Serializable, NetSerializable]
public enum VehicleKitezhFuel : byte
{
    Empty,
    BGel,
    HighCombustion,
    Napalm
}

public static class VehicleKitezhFuelHelper
{
    public static VehicleKitezhFuel GetFuel(Solution solution)
    {
        if (solution.Volume <= 0 || solution.Contents.Count == 0)
            return VehicleKitezhFuel.Empty;

        return solution.Contents[0].Reagent.Prototype.ToString() switch
        {
            "RMCBGel" => VehicleKitezhFuel.BGel,
            "RMCNapalmHighCombustion" => VehicleKitezhFuel.HighCombustion,
            "RMCNapalmUT" => VehicleKitezhFuel.Napalm,
            _ => VehicleKitezhFuel.Empty
        };
    }
}
