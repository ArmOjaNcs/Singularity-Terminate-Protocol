using ECS.WeaponComponents;

public static class WeaponTypeExtensions
{
    public static bool IsTurret(this WeaponType type)
    {
        return type == WeaponType.Turret || type == WeaponType.ElectricTurret;
    }

    public static bool UsesRipperAttack(this WeaponType type)
    {
        return type == WeaponType.Ripper || type == WeaponType.OmegaRipper;
    }

    public static bool UsesSwordAttack(this WeaponType type)
    {
        return type == WeaponType.Sword || type == WeaponType.Shuriken;
    }

    public static bool UsesOrbitAttack(this WeaponType type)
    {
        return type == WeaponType.Axe || type == WeaponType.BladeGuard;
    }
}