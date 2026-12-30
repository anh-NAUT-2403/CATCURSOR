using System.Windows;

namespace MeoCursor;

internal enum CatPose { Run, Play, LiePlay }

internal sealed class CatMotion
{
    private const double StopGap = 36;
    private const double IdleDelay = 0.35;
    private const double IdlePhaseSeconds = 4.5;

    private Point movementAnchor;
    private Vector velocity;
    private double lastMovement;
    private double lastTime;
    private bool initialized;
    private double angle = Math.PI / 2;
    private double stride;

    private bool inIdle;
    private double idleStart;
    private int lastIdlePhase = -1;
    private double orbitAngle;
    private int orbitDir = -1;

    public CatMotion(Point start)
    {
        movementAnchor = start;
        Position = start - new Vector(StopGap, 0);
    }

    public Point Position { get; private set; }
    public double Angle => angle * 180 / Math.PI;
    public double Cycle { get; private set; }
    public CatPose Pose { get; private set; }
    public double Speed => velocity.Length;
    public double Recline { get; private set; }

    public void Update(Point pointer, double time)
    {
        if (!initialized)
        {
            initialized = true;
            lastTime = lastMovement = time;
            return;
        }
        double elapsed = Math.Min(.08, time - lastTime);
        if (elapsed <= 0) return;
        lastTime = time;

        if ((pointer - movementAnchor).LengthSquared >= 16)
        {
            lastMovement = time;
            movementAnchor = pointer;
            inIdle = false;
            lastIdlePhase = -1;
        }

        // Substeps keep the steering stable across refresh rates and short stalls.
        int count = (int)Math.Ceiling(elapsed * 120);
        double dt = elapsed / count;
        for (int i = 1; i <= count; i++)
        {
            double now = time - (count - i) * dt;
            Vector toPointer = pointer - Position;
            double dist = toPointer.Length;
            if (now - lastMovement > IdleDelay && (inIdle || (dist <= 50 && Speed < 76)))
                UpdateIdle(pointer, toPointer, dist, now, dt);
            else
                UpdateChase(toPointer, dist, dt);

            double target = Pose == CatPose.LiePlay ? 1 : 0;
            Recline += Math.Clamp(target - Recline, -dt * 7, dt * 5);
        }
    }

    private void UpdateChase(Vector toPointer, double dist, double dt)
    {
        // Approach a soft stopping radius. If the pointer crosses the cat, back
        // away progressively instead of projecting it instantly to a new position.
        Vector direction = dist > 1 ? toPointer / dist : new Vector(Math.Sin(angle), Math.Cos(angle));
        double remaining = dist - StopGap;
        double desiredSpeed = remaining switch
        {
            < -6 => Math.Max(-110, (remaining + 6) * 8),
            < 1 => 0,
            _ => Math.Min(1450, remaining * 5.1)
        };
        var desired = direction * desiredSpeed;
        double response = Vector.Multiply(desired, velocity) < velocity.LengthSquared ? 17 : 10;
        velocity += (desired - velocity) * (1 - Math.Exp(-dt * response));
        Position += velocity * dt;
        if (dist > 6)
            TurnToward(direction, dt, 10);
        AdvanceStride(dt);
    }

    private void AdvanceStride(double dt)
    {
        Pose = CatPose.Run;
        stride += Math.Min(Speed / 46, 3.5) * dt;
        Cycle = stride;
    }

    private void UpdateIdle(Point pointer, Vector toPointer, double dist, double time, double dt)
    {
        if (!inIdle)
        {
            inIdle = true;
            idleStart = time;
            lastIdlePhase = -1;
        }

        double idleElapsed = time - idleStart;
        int phase = (int)(idleElapsed / IdlePhaseSeconds) % 3;
        if (phase != lastIdlePhase)
        {
            if (phase == 1)
            {
                orbitAngle = Math.Atan2(Position.Y - pointer.Y, Position.X - pointer.X);
                orbitDir = -orbitDir;
            }
            lastIdlePhase = phase;
        }

        if (phase == 1)
        {
            double t = idleElapsed % IdlePhaseSeconds;
            double ramp = Math.Min(1, Math.Min(t, IdlePhaseSeconds - t) / .45);
            double ease = ramp * ramp * (3 - 2 * ramp);
            orbitAngle += 2.6 * orbitDir * ease * dt;
            var radial = new Vector(Math.Cos(orbitAngle), Math.Sin(orbitAngle));
            var tangent = new Vector(-radial.Y * orbitDir, radial.X * orbitDir);
            Point target = pointer + radial * (StopGap + 12 * ease);
            Vector step = (target - Position) * (1 - Math.Exp(-dt * 12));
            Position += step;
            velocity = step / dt;
            TurnToward(tangent * ease - radial * (1 - ease), dt, 10);
            AdvanceStride(dt);
            return;
        }

        // Phase 0: lie down and play with yarn; Phase 2: paw at yarn upright.
        double desiredGap = phase == 0 ? 36 : 34;
        if (dist > 0.5)
        {
            Point target = pointer - (toPointer / dist) * desiredGap;
            Position += (target - Position) * (1 - Math.Exp(-dt * 8));
            TurnToward(toPointer, dt, 8);
        }
        velocity *= Math.Exp(-dt * 12);
        Pose = phase == 0 ? CatPose.LiePlay : CatPose.Play;
        Cycle = (idleElapsed % IdlePhaseSeconds) * 4 / IdlePhaseSeconds;
    }

    private void TurnToward(Vector direction, double dt, double maxRate)
    {
        double targetAngle = Math.Atan2(direction.X, direction.Y);
        double turn = Math.IEEERemainder(targetAngle - angle, Math.Tau);
        if (Math.Abs(turn) > .04)
            angle += Math.Clamp(turn * (1 - Math.Exp(-dt * 12)), -dt * maxRate, dt * maxRate);
    }
}
