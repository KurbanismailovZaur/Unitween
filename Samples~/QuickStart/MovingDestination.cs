using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unitween;

namespace Unitween.Samples
{
    /// <summary>Назначьте цель и перемещайте её в Scene во время полёта.</summary>
    public sealed class MovingDestination : MonoBehaviour
    {
        [SerializeField] private Transform _destination;
        [SerializeField, Min(.01f)] private float _seconds = 2f;

        private void Start()
        {
            if (_destination && _destination != transform)
                FlyAsync(destroyCancellationToken).Forget();
            else Debug.LogWarning("Assign a different Transform as Destination.", this);
        }

        private async UniTask FlyAsync(CancellationToken cancellationToken)
        {
            var origin = transform.position;
            var flight = Tween.Follow(() => transform.position, p => transform.position = p,
                () => _destination.position, _seconds).SetEase(Ease.InOutSine);

            await Tween.Sequence()
                .Append(flight)
                .Append(transform.DoPunchLocalScale(Vector3.one * .25f, .35f, 4))
                .AppendInterval(.3f)
                .Append(transform.DoPosition(origin, _seconds).SetEase(Ease.InOutCubic))
                .SetLink(_destination.gameObject)
                .Play()
                .WaitAsync(cancellationToken);
        }
    }
}
