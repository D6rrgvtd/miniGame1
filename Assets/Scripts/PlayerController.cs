using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KTC.Scene.Race
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : NetworkBehaviour
    {
        private const float MOVE_SPEED = 6f;
        private const float JUMP_FORCE = 7f;
        private float _knockbackUntil = 0f;
        private const float GROUND_NORMAL_THRESHOLD = 0.5f;

        private Rigidbody _rigidbody = null;
        private Vector3 _respawnPosition = Vector3.zero;
        private bool _isGrounded = false;
        private bool _isRespawning = false;
        private bool _isCleared = false;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
        }

        public override void OnNetworkSpawn()
        {
            _respawnPosition = transform.position;

            // 他人のキャラクターは物理演算をオフにし、ネットワークからの位置同期に任せる
            if (!IsOwner)
            {
                _rigidbody.isKinematic = true;
            }
        }

        private void Update()
        {
            if (!IsOwner || Keyboard.current == null || _isRespawning || _isCleared)
            {
                return;
            }

            if (Keyboard.current.spaceKey.wasPressedThisFrame && _isGrounded)
            {
                _rigidbody.AddForce(
                    Vector3.up * JUMP_FORCE,
                    ForceMode.Impulse
                );

                _isGrounded = false;
            }
        }

        private void FixedUpdate()
        {
            if (!IsOwner || _isRespawning || _isCleared)
            {
                return;
            }

            if (Time.time < _knockbackUntil)
            {
                return;
            }

            if (Keyboard.current == null)
            {
                return;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (Keyboard.current.aKey.isPressed) horizontal -= 1f;
            if (Keyboard.current.dKey.isPressed) horizontal += 1f;
            if (Keyboard.current.sKey.isPressed) vertical -= 1f;
            if (Keyboard.current.wKey.isPressed) vertical += 1f;

            Vector3 movement = new Vector3(
                horizontal,
                0f,
                vertical
            ).normalized;

            Vector3 velocity = _rigidbody.linearVelocity;
            velocity.x = movement.x * MOVE_SPEED;
            velocity.z = movement.z * MOVE_SPEED;

            _rigidbody.linearVelocity = velocity;
        }

        private void OnCollisionStay(Collision collision)
        {
            if (!IsOwner) return;

            foreach (ContactPoint contact in collision.contacts)
            {
                if (contact.normal.y > GROUND_NORMAL_THRESHOLD)
                {
                    _isGrounded = true;
                    return;
                }
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (!IsOwner) return;
            _isGrounded = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsOwner) return;

            if (other.gameObject.name == ConstRace.FALL_ZONE_NAME && !_isRespawning)
            {
                StartCoroutine(RespawnAsync());
            }
        }

        private IEnumerator RespawnAsync()
        {
            _isRespawning = true;

            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;

            yield return new WaitForSeconds(ConstRace.RESPAWN_DELAY);

            _rigidbody.position = _respawnPosition;
            _rigidbody.rotation = Quaternion.identity;

            _isGrounded = false;
            _isRespawning = false;
        }

        public void SetCheckpoint(Vector3 checkpointPosition)
        {
            if (!IsOwner) return;

            _respawnPosition = new Vector3(
                checkpointPosition.x,
                ConstRace.RESPAWN_HEIGHT,
                checkpointPosition.z
            );
        }

        public void CompleteRace()
        {
            if (!IsOwner) return;

            _isCleared = true;

            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }

        public void ApplyKnockback(Vector3 force, float duration)
        {
            if (!IsOwner || _isRespawning || _isCleared)
            {
                return;
            }

            _knockbackUntil = Time.time + duration;

            _rigidbody.AddForce(
                force,
                ForceMode.Impulse
            );
        }
    }
}
