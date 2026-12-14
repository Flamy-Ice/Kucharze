using UnityEngine;

namespace ModularMovement
{
    // Receives a walking contact from an authoritative player motor.
    public interface IPlayerContactBody
    {
        void ReceiveWalkingContact(Vector3 velocity);
    }
}
