namespace Taken
{
    // One behaviour of a fighter (idle, attack, block...). T is seconds spent in the state.
    public abstract class FState
    {
        public Fighter F;
        public float T;
        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }
    }

    public class StateMachine
    {
        readonly Fighter owner;
        public FState Current { get; private set; }

        public StateMachine(Fighter owner) { this.owner = owner; }

        public void Change(FState next)
        {
            Current?.Exit();
            Current = next;
            next.F = owner;
            next.T = 0f;
            next.Enter();
        }

        public void Tick(float dt)
        {
            if (Current == null) return;
            Current.T += dt;
            Current.Tick(dt);
        }
    }
}
