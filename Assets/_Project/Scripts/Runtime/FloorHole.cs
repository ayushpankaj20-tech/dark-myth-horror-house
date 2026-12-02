using System.Collections;
using UnityEngine;

namespace HH
{
    /// <summary>
    /// A hole in the floor (study -> basement storage). The player can drop through it: the floor cracks
    /// (the tall one upstairs hears it) and the landing below is a loud crash (the crawler hears it).
    /// </summary>
    public class FloorHole : MonoBehaviour
    {
        float cooldown;

        void OnTriggerEnter(Collider other)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (!pc || Time.time < cooldown) return;
            cooldown = Time.time + 3f;
            StartCoroutine(Fall(pc));
        }

        IEnumerator Fall(PlayerController pc)
        {
            Vector3 top = transform.position + Vector3.up * 0.4f;
            SFX.Play("floor_creak", top, 1f, 0.05f, 30f, 0.7f);
            NoiseSystem.Emit(top, 24f, "floor_break", Hearer.All);
            var cc = pc.GetComponent<CharacterController>();
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                if (pc.transform.position.y < transform.position.y - 2.5f && (!cc || cc.isGrounded)) break;
                yield return null;
            }
            Vector3 p = pc.transform.position + Vector3.up * 0.3f;
            SFX.Play("weapon_hit", p, 1f, 0.05f, 35f, 0.55f);
            SFX.Play("item_drop", p, 1f, 0.05f, 35f, 0.5f);
            NoiseSystem.Emit(p, 26f, "landing", Hearer.All);
            HUD.Important("I crash down into the basement. That was LOUD.", 3f);
        }
    }
}
