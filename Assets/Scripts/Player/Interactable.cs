using System.Collections.Generic;
using DungeonSkills.UI;
using UnityEngine;

namespace DungeonSkills.Player
{
    /// <summary>Something the player can walk up to and use (portal, stash, merchant, ore node...).</summary>
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public string DisplayName = "Interact";
        public string Verb = "Use";
        [TextArea] public string Message;
        public float Radius = 2.6f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public virtual void Interact(PlayerInteractor player)
        {
            if (!string.IsNullOrEmpty(Message) && Hud.Instance != null) Hud.Instance.Toast(Message);
        }
    }
}
