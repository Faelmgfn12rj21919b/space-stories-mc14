using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._RMC14.Vehicle;

[RegisterComponent]
public sealed partial class VehicleVinetaComponent : Component;

[RegisterComponent, NetworkedComponent]
public sealed partial class VehicleVinetaUserComponent : Component
{
    // Server-only restore point; the marker itself drives the client vision effect.
    public Vector2 PreviousZoom;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class VehicleFlamerNozzleComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Enabled;
}
