namespace LabaPYAT
{
    public class CPlayerState
    {
        public string Gold { get; set; } = "0";
        public string Damage { get; set; } = "10";
        public string UpgradeCost { get; set; } = "100";
        public int Level { get; set; } = 1;
        public string CooldownUpgradeCost { get; set; } = "150";
        public double CooldownDuration { get; set; } = 0.5;
        public int StageLevel { get; set; } = 0;
        public int SpheresCollected { get; set; } = 0;
    }
}