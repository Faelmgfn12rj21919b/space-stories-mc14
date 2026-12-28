using Content.Shared._RMC14.Vehicle;
using Content.Shared.Chemistry.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.Server._RMC14.Vehicle;

public sealed partial class VehicleKitezhTankSystem : EntitySystem
{
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<VehicleKitezhTankComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<VehicleKitezhTankComponent, SolutionContainerChangedEvent>(OnSolutionChanged);
    }

    private void OnMapInit(Entity<VehicleKitezhTankComponent> ent, ref MapInitEvent args)
    {
        UpdateFuelVisual(ent);
    }

    private void OnSolutionChanged(Entity<VehicleKitezhTankComponent> ent, ref SolutionContainerChangedEvent args)
    {
        if (args.SolutionId == "rmc_flamer_tank")
            UpdateFuelVisual(ent);
    }

    private void UpdateFuelVisual(EntityUid uid)
    {
        var fuel = VehicleKitezhFuel.Empty;
        if (_solutions.TryGetSolution(uid, "rmc_flamer_tank", out _, out var solution) &&
            solution.Contents.Count > 0)
        {
            fuel = solution.Contents[0].Reagent.Prototype.ToString() switch
            {
                "RMCBGel" => VehicleKitezhFuel.BGel,
                "RMCNapalmHighCombustion" => VehicleKitezhFuel.HighCombustion,
                "RMCNapalmUT" => VehicleKitezhFuel.Napalm,
                _ => VehicleKitezhFuel.Empty
            };
        }
        _appearance.SetData(uid, VehicleKitezhFuelVisuals.Fuel, fuel);
    }
}
