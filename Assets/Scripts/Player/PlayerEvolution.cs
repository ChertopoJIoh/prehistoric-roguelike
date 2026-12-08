using System;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Меняет облик игрока при достижении уровней эволюции.</summary>
    internal sealed class PlayerEvolution : MonoBehaviour
    {
        private const float FlashDuration = 0.55f;
        private PlayerAttributes attributes;
        private SpriteRenderer body;
        private SpriteRenderer flash;
        private EvolutionStage[] stages;
        private float flashRemaining;
        private float noticeEndsAt;

        internal EvolutionStage Current { get; private set; }
        internal bool NoticeVisible => Time.time < noticeEndsAt;

        internal void Init(PlayerAttributes stats, SpriteRenderer renderer)
        {
            attributes = stats;
            body = renderer;
            stages = Resources.LoadAll<EvolutionStage>("Evolution");
            Array.Sort(stages, (a, b) => a.requiredLevel.CompareTo(b.requiredLevel));

            var glow = new GameObject("Evolution Flash");
            glow.transform.SetParent(body.transform, false);
            flash = glow.AddComponent<SpriteRenderer>();
            flash.sortingOrder = body.sortingOrder + 2;
            flash.enabled = false;
            UpdateStage(attributes.Level);
            attributes.LeveledUp += OnLeveledUp;
        }

        private void OnDestroy()
        {
            if (attributes != null)
                attributes.LeveledUp -= OnLeveledUp;
        }

        private void OnLeveledUp(int level)
        {
            EvolutionStage previous = Current;
            UpdateStage(level);
            bool evolved = Current != previous;
            if (evolved)
                noticeEndsAt = Time.time + 2.2f;

            GameAudio.Play(evolved ? "Evolution" : "LevelUp");
            flash.sprite = body.sprite;
            flash.color = new Color(1f, 0.88f, 0.48f, 0.75f);
            flash.transform.localScale = Vector3.one;
            flash.enabled = true;
            flashRemaining = evolved ? FlashDuration : FlashDuration * 0.55f;
        }

        private void UpdateStage(int level)
        {
            foreach (EvolutionStage stage in stages)
            {
                if (stage.requiredLevel > level)
                    break;
                Current = stage;
            }
            if (Current != null && Current.appearance != null)
                body.sprite = Current.appearance;
        }

        private void LateUpdate()
        {
            if (flash == null || !flash.enabled)
                return;

            flashRemaining -= Time.deltaTime;
            if (flashRemaining <= 0f)
            {
                flash.enabled = false;
                return;
            }

            float fade = Mathf.Clamp01(flashRemaining / FlashDuration);
            flash.color = new Color(1f, 0.88f, 0.48f, 0.75f * fade);
            flash.transform.localScale = Vector3.one * Mathf.Lerp(1.16f, 1f, fade);
        }
    }
}
