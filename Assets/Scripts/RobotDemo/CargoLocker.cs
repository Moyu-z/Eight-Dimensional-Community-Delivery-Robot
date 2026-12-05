using FutureCommunity.Robots;
using UnityEngine;

namespace FutureCommunity.Demo
{
    /// <summary>
    /// 精细货柜：柜门绕铰链开合、LED 呼吸/变色、屏幕闪烁。
    /// 由 CargoHub 在机器人到达时触发开门动画。
    /// </summary>
    public class CargoLocker : MonoBehaviour
    {
        [Header("结构")]
        public Transform doorPivot;
        public Renderer led;
        public Renderer screen;
        public Renderer accentBar;

        [Header("动画")]
        public float openAngle = 105f;
        public float doorSpeed = 170f;
        public float autoCloseSeconds = 8f;

        private bool _open;
        private float _angle;
        private float _closeAt;
        private MaterialPropertyBlock _block;
        private Color _accent = new Color(0.10f, 0.85f, 0.95f);
        private DeliveryRobotController _watcher;
        private float _watchDistance = 2.8f;
        private DeliveryRobotController _reservedBy;
        private float _reservedAt;

        public bool IsOpen => _open;

        /// <summary>当前占用这扇门的机器人（一站多机时用来避免两台车抢同一扇门）。</summary>
        public DeliveryRobotController ReservedBy => _reservedBy;

        /// <summary>这扇门能不能给这台车用：门没开、且没被别的车预定。</summary>
        public bool AvailableFor(DeliveryRobotController robot)
        {
            if (_open)
            {
                return false;
            }

            return _reservedBy == null || _reservedBy == robot;
        }

        /// <summary>预定这扇门；已被别的车占用时返回 false。</summary>
        public bool TryReserve(DeliveryRobotController robot)
        {
            if (robot == null)
            {
                return false;
            }

            if (_reservedBy != null && _reservedBy != robot)
            {
                return false;
            }

            _reservedBy = robot;
            _reservedAt = Time.time;
            return true;
        }

        /// <summary>释放占用；不传机器人时强制释放。</summary>
        public void Release(DeliveryRobotController robot = null)
        {
            if (robot == null || _reservedBy == robot)
            {
                _reservedBy = null;
            }
        }

        /// <summary>在一组柜门里挑一台离机器人最近、空着且能预定的，预定并返回。</summary>
        public static CargoLocker ReserveNearest(CargoLocker[] lockers, DeliveryRobotController robot)
        {
            if (lockers == null || robot == null)
            {
                return null;
            }

            CargoLocker best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < lockers.Length; i++)
            {
                CargoLocker locker = lockers[i];
                if (locker == null || !locker.AvailableFor(robot))
                {
                    continue;
                }

                float distance = Vector3.Distance(locker.transform.position, robot.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = locker;
                }
            }

            return best != null && best.TryReserve(robot) ? best : null;
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
        }

        public void SetAccent(Color color)
        {
            _accent = color;
        }

        public void Open()
        {
            _open = true;
            _closeAt = Time.time + 30f;
        }

        /// <summary>为指定机器人开门：机器人离开柜子一定距离后自动关门，而不是死等计时。</summary>
        public void OpenFor(DeliveryRobotController robot)
        {
            _watcher = robot;
            if (robot != null)
            {
                _reservedBy = robot;
            }

            Open();
        }

        public void Close()
        {
            _open = false;
        }

        private void Update()
        {
            if (_open)
            {
                if (_watcher != null)
                {
                    if (Vector3.Distance(_watcher.transform.position, transform.position) > _watchDistance)
                    {
                        _open = false;
                        _watcher = null;

                        // 车走了，这扇门的占用一起解掉。
                        _reservedBy = null;
                    }
                }
                else if (Time.time >= _closeAt)
                {
                    _open = false;
                }
            }

            // 预定了却一直没来（任务取消/规划失败）就超时释放，避免柜门被永久占住。
            if (_reservedBy != null && !_open && Time.time - _reservedAt > 90f)
            {
                _reservedBy = null;
            }

            float target = _open ? openAngle : 0f;
            if (!Mathf.Approximately(_angle, target))
            {
                _angle = Mathf.MoveTowards(_angle, target, doorSpeed * Time.deltaTime);
                if (doorPivot != null)
                {
                    doorPivot.localRotation = Quaternion.Euler(0f, -_angle, 0f);
                }
            }

            ApplyGlow();
        }

        private void ApplyGlow()
        {
            if (_block == null)
            {
                return;
            }

            float breath = 0.55f + Mathf.PingPong(Time.time * 0.8f, 0.45f);
            Color ledColor = _open ? _accent * 2.4f : _accent * breath;

            if (led != null)
            {
                led.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", ledColor);
                _block.SetColor("_EmissionColor", ledColor);
                led.SetPropertyBlock(_block);
            }

            if (screen != null)
            {
                float flicker = 0.7f + Mathf.PerlinNoise(Time.time * 3f, 0.3f) * 0.5f;
                Color screenColor = Color.Lerp(new Color(0.04f, 0.16f, 0.22f), _accent, 0.55f + flicker * 0.35f);
                screen.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", screenColor);
                _block.SetColor("_EmissionColor", screenColor * 2.2f);
                screen.SetPropertyBlock(_block);
            }

            if (accentBar != null)
            {
                accentBar.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", _accent);
                _block.SetColor("_EmissionColor", _accent * 0.8f);
                accentBar.SetPropertyBlock(_block);
            }
        }
    }
}
