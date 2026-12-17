using System;
using Avalonia;

namespace DesktopPet.Avalonia;

/// <summary>
/// Finite state machine that decides what the cat does, where it walks, and
/// when it sleeps. It works entirely in screen pixels so it can roam across
/// monitors while never leaving the current monitor's working area.
/// </summary>
internal sealed class PetBrain
{
    public const int WindowSize = 96;
    public const int SpriteScale = 2;

    private const double AutoSleepSeconds = 75.0;
    private const double ChaseStopDistance = 64.0;
    private const double RunDistance = 240.0;
    private const double WalkSpeed = 58.0;
    private const double ChaseWalkSpeed = 108.0;
    private const double RunSpeed = 205.0;
    private const double PounceDuration = 0.52;

    // Offset from the window's top-left corner to the cat's visual center.
    private const int CenterOffsetX = WindowSize / 2;
    private const int CenterOffsetY = (WindowSize / 2) + 4;

    private readonly Random _random = new();
    private readonly Func<PixelPoint, PixelRect> _workingAreaFor;

    private Point _position;
    private Point _velocity;
    private Point _target;
    private Point _pounceStart;
    private Point _pounceDirection;
    private float _pounceTravel;

    private PetState _state = PetState.Idle;
    private PetMode _mode = PetMode.FreeRoam;

    private double _animationTime;
    private double _stateTime;
    private double _decisionTimer;
    private double _stateDuration;
    private double _idleCursorTime;
    private double _cursorSpeed;
    private double _pounceCooldown;
    private double _spookCooldown;
    private double _chaseHold;
    private double _pounceTime;

    private PixelPoint _lastCursor;
    private bool _hasCursor;
    private bool _dragging;

    public PetBrain(
        PixelPoint startLocation,
        PixelPoint initialCursor,
        Func<PixelPoint, PixelRect> workingAreaFor)
    {
        _position = new Point(startLocation.X, startLocation.Y);
        _decisionTimer = 1.5;
        _lastCursor = initialCursor;
        _hasCursor = true;
        _workingAreaFor = workingAreaFor;
        ClampToScreen();
    }

    public PetState State => _state;

    public PetMode Mode => _mode;

    public double AnimationTime => _animationTime;

    public bool Flip { get; private set; }

    public PixelPoint Location => new(
        (int)Math.Round(_position.X, MidpointRounding.AwayFromZero),
        (int)Math.Round(_position.Y, MidpointRounding.AwayFromZero));

    public bool IsDragging => _dragging;

    private Point CatCenter => new(_position.X + CenterOffsetX, _position.Y + CenterOffsetY);

    public void Update(PixelPoint cursor, double deltaSeconds)
    {
        float dt = (float)Math.Clamp(deltaSeconds, 0.0, 0.25);
        if (dt <= 0f)
        {
            return;
        }

        _animationTime += dt;

        if (_dragging)
        {
            return;
        }

        _stateTime += dt;
        _pounceCooldown = Math.Max(0.0, _pounceCooldown - dt);
        _spookCooldown = Math.Max(0.0, _spookCooldown - dt);

        double cursorDx = cursor.X - _lastCursor.X;
        double cursorDy = cursor.Y - _lastCursor.Y;
        double cursorMoved = Math.Sqrt((cursorDx * cursorDx) + (cursorDy * cursorDy));

        if (!_hasCursor)
        {
            _hasCursor = true;
            cursorMoved = 0.0;
            _lastCursor = cursor;
        }

        if (cursorMoved > 2.0)
        {
            _idleCursorTime = 0.0;
        }
        else
        {
            _idleCursorTime += dt;
        }

        double instantSpeed = cursorMoved / dt;
        _cursorSpeed = (_cursorSpeed * 0.72) + (instantSpeed * 0.28);
        _lastCursor = cursor;

        Point center = CatCenter;
        Point cursorPoint = new(cursor.X, cursor.Y);
        double distanceToCursor = Distance(center, cursorPoint);

        if (_state == PetState.Sleep && _mode != PetMode.Sleep && cursorMoved > 6.0)
        {
            SetState(PetState.Idle);
        }

        if (_spookCooldown <= 0.0 &&
            _cursorSpeed > 1650.0 &&
            distanceToCursor < 155.0 &&
            _mode != PetMode.Chase &&
            _state != PetState.Pounce &&
            _state != PetState.Spooked)
        {
            _spookCooldown = 5.0;
            _velocity = default;
            SetState(PetState.Spooked);
        }

        if (_mode == PetMode.FreeRoam &&
            _idleCursorTime > AutoSleepSeconds &&
            _state != PetState.Sleep &&
            _state != PetState.Pounce &&
            _state != PetState.Spooked &&
            _state != PetState.Meow)
        {
            _velocity = default;
            SetState(PetState.Sleep);
        }

        // The cat cannot leave its monitor's working area, so chase the nearest
        // point it can reach. Otherwise it would walk against the edge forever
        // when the cursor is over the taskbar or on another monitor.
        Point chaseTarget = ClampToReachable(cursorPoint, WorkingAreaFor(center));
        double chaseDistance = Distance(center, chaseTarget);

        switch (_state)
        {
            case PetState.Idle:
                UpdateIdle(dt, chaseTarget, center, chaseDistance);
                break;

            case PetState.Walk:
                UpdateWalk(dt, chaseTarget);
                break;

            case PetState.RunChase:
                UpdateRunChase(dt, chaseTarget, chaseDistance);
                break;

            case PetState.Pounce:
                UpdatePounce(dt);
                break;

            case PetState.Groom:
            case PetState.Scratch:
            case PetState.Spooked:
            case PetState.Meow:
                _velocity = default;
                if (_stateTime >= _stateDuration)
                {
                    SetState(PetState.Idle);
                }

                break;

            case PetState.Sleep:
                _velocity = default;
                break;
        }

        ClampToScreen();
    }

    public void SetMode(PetMode mode)
    {
        // Sleep can be requested again while the cat is awake after a scare.
        if (_mode == mode && (mode != PetMode.Sleep || _state == PetState.Sleep))
        {
            return;
        }

        _mode = mode;
        _idleCursorTime = 0.0;
        _spookCooldown = 2.0;

        if (mode == PetMode.Sleep)
        {
            _velocity = default;
            SetState(PetState.Sleep);
            return;
        }

        if (_state == PetState.Sleep || _state == PetState.Pounce || _state == PetState.Spooked || _state == PetState.Meow)
        {
            SetState(PetState.Idle);
        }
        else if (mode == PetMode.FreeRoam && (_state == PetState.Walk || _state == PetState.RunChase))
        {
            SetState(PetState.Idle);
        }

        _chaseHold = 0.0;
    }

    public void Poke()
    {
        _idleCursorTime = 0.0;
        _velocity = default;

        if (_mode == PetMode.Sleep)
        {
            _mode = PetMode.FreeRoam;
        }

        if (_state == PetState.Sleep || _state == PetState.Spooked)
        {
            SetState(PetState.Meow);
        }
        else if (_state == PetState.Meow)
        {
            SetState(PetState.Spooked);
        }
        else
        {
            SetState(PetState.Meow);
        }
    }

    public void RequestGroom()
    {
        _idleCursorTime = 0.0;
        _velocity = default;

        if (_mode == PetMode.Sleep)
        {
            _mode = PetMode.FreeRoam;
        }

        if (_state != PetState.Pounce)
        {
            SetState(PetState.Groom);
        }
    }

    public void SetDragging(bool dragging)
    {
        if (_dragging == dragging)
        {
            return;
        }

        _dragging = dragging;
        _velocity = default;
        _idleCursorTime = 0.0;

        if (dragging)
        {
            if (_mode == PetMode.Sleep)
            {
                _mode = PetMode.FreeRoam;
            }

            SetState(PetState.Spooked);
        }
        else
        {
            ClampToScreen();
            SetState(PetState.Meow);
        }
    }

    public void SyncLocation(PixelPoint location, bool clamp)
    {
        _position = new Point(location.X, location.Y);

        if (clamp)
        {
            ClampToScreen();
        }
    }

    private void UpdateIdle(float dt, Point cursor, Point center, double distanceToCursor)
    {
        if (_mode == PetMode.Chase)
        {
            if (distanceToCursor > ChaseStopDistance + 26.0)
            {
                SetState(distanceToCursor > RunDistance ? PetState.RunChase : PetState.Walk);
                return;
            }

            FaceTowards(cursor, center);
            _chaseHold += dt;

            if (_pounceCooldown <= 0.0 &&
                _chaseHold > 0.55 &&
                distanceToCursor < 130.0 &&
                distanceToCursor > 18.0)
            {
                StartPounce(cursor);
            }

            return;
        }

        _decisionTimer -= dt;
        if (_decisionTimer > 0.0)
        {
            return;
        }

        if (_mode == PetMode.Sleep)
        {
            // Something woke the cat up; settle down again.
            SetState(PetState.Sleep);
        }
        else
        {
            ChooseFreeAction(center);
        }
    }

    private void UpdateWalk(float dt, Point cursor)
    {
        Point target;
        double speed;
        double stopDistance;

        if (_mode == PetMode.Chase)
        {
            target = cursor;
            speed = ChaseWalkSpeed;
            stopDistance = ChaseStopDistance;

            if (Distance(CatCenter, cursor) > RunDistance)
            {
                SetState(PetState.RunChase);
                return;
            }
        }
        else
        {
            target = _target;
            speed = WalkSpeed;
            stopDistance = 6.0;
        }

        if (Distance(CatCenter, target) <= stopDistance + 7.0)
        {
            _velocity = default;
            SetState(PetState.Idle);
            return;
        }

        MoveTowards(target, (float)speed, dt, (float)stopDistance);

        if (_mode == PetMode.FreeRoam && _stateTime > 14.0)
        {
            SetState(PetState.Idle);
        }
    }

    private void UpdateRunChase(float dt, Point cursor, double distanceToCursor)
    {
        if (distanceToCursor < RunDistance - 45.0)
        {
            SetState(PetState.Walk);
            return;
        }

        MoveTowards(cursor, (float)RunSpeed, dt, (float)ChaseStopDistance);

        if (Distance(CatCenter, cursor) < ChaseStopDistance + 18.0)
        {
            SetState(PetState.Idle);
        }
    }

    private void UpdatePounce(float dt)
    {
        _pounceTime += dt;
        float t = (float)Math.Clamp(_pounceTime / PounceDuration, 0.0, 1.0);
        float eased = 1f - ((1f - t) * (1f - t));

        _position = new Point(
            _pounceStart.X + (_pounceDirection.X * _pounceTravel * eased),
            _pounceStart.Y + (_pounceDirection.Y * _pounceTravel * eased));

        if (Math.Abs(_pounceDirection.X) > 0.05f)
        {
            Flip = _pounceDirection.X < 0f;
        }

        if (t >= 1f)
        {
            _velocity = default;
            SetState(PetState.Idle);
        }
    }

    private void ChooseFreeAction(Point center)
    {
        double roll = _random.NextDouble();

        if (roll < 0.56)
        {
            _target = PickWanderTarget(center);
            SetState(PetState.Walk);
        }
        else if (roll < 0.78)
        {
            SetState(PetState.Groom);
        }
        else if (roll < 0.90)
        {
            SetState(PetState.Scratch);
        }
        else
        {
            _decisionTimer = 1.4 + (_random.NextDouble() * 2.2);
        }
    }

    private Point PickWanderTarget(Point center)
    {
        PixelRect area = WorkingAreaFor(center);
        float x = area.X + (float)(_random.NextDouble() * area.Width);
        int verticalWindow = Math.Max(24, Math.Min(180, area.Height / 3));
        float y = (float)center.Y - verticalWindow + (float)(_random.NextDouble() * verticalWindow * 2.0);

        return ClampToReachable(new Point(x, y), area);
    }

    /// <summary>
    /// Moves a point to the nearest position the cat's center can occupy while
    /// the whole window stays inside <paramref name="area"/>.
    /// </summary>
    private static Point ClampToReachable(Point point, PixelRect area)
    {
        int minX = area.X + CenterOffsetX;
        int maxX = Math.Max(minX, area.Right - WindowSize + CenterOffsetX);
        int minY = area.Y + CenterOffsetY;
        int maxY = Math.Max(minY, area.Bottom - WindowSize + CenterOffsetY);

        return new Point(Math.Clamp(point.X, minX, maxX), Math.Clamp(point.Y, minY, maxY));
    }

    private void StartPounce(Point cursor)
    {
        Point center = CatCenter;
        double dx = cursor.X - center.X;
        double dy = cursor.Y - center.Y;
        double distance = Math.Sqrt((dx * dx) + (dy * dy));

        if (distance < 0.01)
        {
            return;
        }

        _pounceDirection = new Point(dx / distance, dy / distance);
        _pounceTravel = (float)Math.Clamp(distance - 48.0, 0.0, 42.0);
        _pounceStart = _position;
        _pounceTime = 0.0;
        _pounceCooldown = 3.2 + (_random.NextDouble() * 2.2);
        _velocity = default;

        if (Math.Abs(_pounceDirection.X) > 0.05)
        {
            Flip = _pounceDirection.X < 0.0;
        }

        SetState(PetState.Pounce);
    }

    private void MoveTowards(Point target, float speed, float dt, float stopDistance)
    {
        Point center = CatCenter;
        double dx = target.X - center.X;
        double dy = target.Y - center.Y;
        double distance = Math.Sqrt((dx * dx) + (dy * dy));

        if (distance <= stopDistance)
        {
            _velocity = default;
            return;
        }

        double nx = dx / distance;
        double ny = dy / distance;
        double slowDown = Math.Clamp((distance - stopDistance) / 75.0, 0.16, 1.0);
        double desiredX = nx * speed * slowDown;
        double desiredY = ny * speed * slowDown;
        double blend = 1.0 - Math.Exp(-13.0 * dt);

        _velocity = new Point(
            _velocity.X + ((desiredX - _velocity.X) * blend),
            _velocity.Y + ((desiredY - _velocity.Y) * blend));

        _position = new Point(
            _position.X + (_velocity.X * dt),
            _position.Y + (_velocity.Y * dt));

        if (Math.Abs(_velocity.X) > 12.0)
        {
            Flip = _velocity.X < 0.0;
        }
    }

    private void FaceTowards(Point cursor, Point center)
    {
        if (cursor.X < center.X - 4.0)
        {
            Flip = true;
        }
        else if (cursor.X > center.X + 4.0)
        {
            Flip = false;
        }
    }

    private void SetState(PetState state)
    {
        if (_state == state)
        {
            return;
        }

        _state = state;
        _stateTime = 0.0;
        _animationTime = 0.0;
        _chaseHold = 0.0;

        switch (state)
        {
            case PetState.Idle:
                _decisionTimer = 1.4 + (_random.NextDouble() * 2.6);
                break;

            case PetState.Groom:
                _stateDuration = 2.7;
                break;

            case PetState.Scratch:
                _stateDuration = 2.1;
                break;

            case PetState.Spooked:
                _stateDuration = 1.45;
                break;

            case PetState.Meow:
                _stateDuration = 1.35;
                break;

            case PetState.Sleep:
                _velocity = default;
                break;
        }
    }

    private void ClampToScreen()
    {
        PixelRect area = WorkingAreaFor(CatCenter);
        float minX = area.X;
        float maxX = Math.Max(minX, area.Right - WindowSize);
        float minY = area.Y;
        float maxY = Math.Max(minY, area.Bottom - WindowSize);

        if (_position.X < minX)
        {
            _position = new Point(minX, _position.Y);
            _velocity = new Point(0, _velocity.Y);
        }
        else if (_position.X > maxX)
        {
            _position = new Point(maxX, _position.Y);
            _velocity = new Point(0, _velocity.Y);
        }

        if (_position.Y < minY)
        {
            _position = new Point(_position.X, minY);
            _velocity = new Point(_velocity.X, 0);
        }
        else if (_position.Y > maxY)
        {
            _position = new Point(_position.X, maxY);
            _velocity = new Point(_velocity.X, 0);
        }
    }

    private PixelRect WorkingAreaFor(Point center)
    {
        PixelRect area = _workingAreaFor(new PixelPoint((int)center.X, (int)center.Y));

        if (area.Width < WindowSize || area.Height < WindowSize)
        {
            area = _workingAreaFor(new PixelPoint(0, 0));
        }

        return area;
    }

    private static double Distance(Point a, Point b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }
}
