using UnityEngine;

namespace MiniGolf
{
    public class GolfCup : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            GolfBall ball = other.GetComponentInParent<GolfBall>();
            if (ball) ball.CompleteHole();
        }

        void OnTriggerStay(Collider other)
        {
            GolfBall ball = other.GetComponentInParent<GolfBall>();
            if (ball) ball.CompleteHole();
        }
    }
}
