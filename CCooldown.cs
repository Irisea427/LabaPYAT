namespace LabaPYAT
{
    public class CCooldown
    {
        private double duration;
        private double remaining;

        public CCooldown(double duration) { this.duration = duration; this.remaining = 0; }

        public double Duration => duration;
        public double Remaining => remaining;
        public bool IsReady => remaining <= 0;

        public void Update(double dt)
        {
            if (remaining > 0)
            {
                remaining -= dt;
                if (remaining < 0) remaining = 0;
            }
        }

        public void Trigger() => remaining = duration;

        public void ReduceDuration(double amount)
        {
            duration -= amount;
            if (duration < 0.05) duration = 0.05;
            if (remaining > duration) remaining = duration;
        }
    }
}