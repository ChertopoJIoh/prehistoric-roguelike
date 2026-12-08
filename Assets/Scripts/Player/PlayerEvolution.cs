using System;
using PrehistoricRoguelike.Core;
using UnityEngine;

namespace PrehistoricRoguelike.Player
{
    /// <summary>Меняет облик игрока при достижении уровней эволюции.</summary>
    internal sealed class PlayerEvolution : MonoBehaviour
    {
        private const float FlashDuration = 0.9f;
        private PlayerAttributes attributes;
        private SpriteRenderer body;
        private SpriteRenderer flash;
        private Sprite[] eraSkins;
        private EvolutionStage[] stages;
        private float flashRemaining;
        private float noticeEndsAt;

        internal EvolutionStage Current { get; private set; }
        internal bool NoticeVisible => Time.time < noticeEndsAt;
        internal EvolutionStage Previous { get; private set; }
        internal int StageIndex => Current == null ? 0 : Array.IndexOf(stages, Current);
        internal Sprite CurrentPortrait => body.sprite;

        internal void Init(PlayerAttributes stats, SpriteRenderer renderer)
        {
            attributes = stats;
            body = renderer;
            stages = Resources.LoadAll<EvolutionStage>("Evolution");
            Array.Sort(stages, (a, b) => a.requiredLevel.CompareTo(b.requiredLevel));

            var glow = new GameObject("Evolution Flash");
            glow.transform.SetParent(body.transform, false);
            flash = glow.AddComponent<SpriteRenderer>();
            flash.sortingOrder = body.sortingOrder + 3;
            flash.enabled = false;
            UpdateStage(attributes.Level);
            attributes.LeveledUp += OnLeveledUp;
        }

        internal void SetEraSkins(Sprite[] skins)
        {
            eraSkins = skins;
            body.sprite = PortraitFor(Current) ?? body.sprite;
        }

        internal Sprite PortraitFor(EvolutionStage stage)
        {
            int index = stage == null ? 0 : Array.IndexOf(stages, stage);
            if (eraSkins != null && index >= 0 && index < eraSkins.Length && eraSkins[index] != null)
                return eraSkins[index];
            return stage?.appearance;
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
            {
                Previous = previous;
                noticeEndsAt = Time.time + 3.5f;
            }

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
            body.sprite = PortraitFor(Current) ?? body.sprite;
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
            flash.transform.localScale = Vector3.one * Mathf.Lerp(1.38f, 1f, fade);
        }
    }
}
