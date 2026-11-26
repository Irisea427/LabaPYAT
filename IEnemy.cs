using System.Numerics;

namespace LabaPYAT
{
    public interface IEnemy
    {
        string Name { get; }
        string TypeLabel { get; }
        string IconName { get; }
        BigNumber BaseLife { get; }
        BigNumber CurrentLife { get; }
        BigNumber Gold { get; }
        bool IsDead { get; }
        bool TakeDamage(BigNumber damage, out BigNumber prize);
    }
}