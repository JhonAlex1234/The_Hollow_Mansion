using UnityEngine;

namespace MiniGolf
{
    public class GolfCup : MonoBehaviour
    {
        [SerializeField] Transform restingPoint;
        void OnTriggerEnter(Collider other)
        {
            GolfBall ball = other.GetComponentInParent<GolfBall>();
            if (ball) ball.CompleteHole(restingPoint);
        }

        void OnTriggerStay(Collider other)
        {
            GolfBall ball = other.GetComponentInParent<GolfBall>();
            if (ball) ball.CompleteHole(restingPoint);
        }
    }
}
