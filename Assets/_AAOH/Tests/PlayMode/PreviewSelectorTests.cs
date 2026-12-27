using System.Collections;
using System.Collections.Generic;
using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AAOH.Tests.PlayMode
{
    public class PreviewSelectorTests
    {
        static Button Key(string name) => GameObject.Find(name).GetComponent<Button>();

        static void CheckHitTarget(string name)
        {
            var button = Key(name);
            var rt = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, name);
            Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>(),
                $"{name} obscured by {hits[0].gameObject.name}");
        }

        [UnityTest]
        public IEnumerator PreviewSelectors_WrapIndependentlyAndStartOnPendingArena()
        {
            yield return SceneManager.LoadSceneAsync("AAOH_Battle");
            yield return new WaitForSecondsRealtime(.55f);
            var setup = Object.FindAnyObjectByType<PreBattleSetupUI>();
            var stage = Object.FindAnyObjectByType<ArenaVisualController>();
            var actor = Object.FindAnyObjectByType<SpriteOpponentStandInSource>().SpriteRenderer;
            var material = actor.sharedMaterial;
            var initial = setup.BuildMatchSetup();
            var shift = Resources.Load<Shader>("AAOH/ArenaShift");
            Assert.IsNotNull(shift);
            Assert.IsTrue(shift.isSupported);
            Assert.IsTrue(setup.transform.Find("ArenaShutters") == null);
            foreach (var key in new[] { "NextOpponent", "PreviousOpponent", "QuickNextGuildBtn", "QuickPrevGuildBtn" })
            {
                CheckHitTarget(key);
                Assert.IsFalse(Key(key).GetComponent<AAOHButtonSfxHook>().enabled);
            }
            foreach (var cue in new[] { "DuelistShift", "ArenaShift" })
                Assert.IsNotNull(Resources.Load<AudioClip>("AAOH/Audio/" + cue));
            Assert.IsTrue(Object.FindAnyObjectByType<AAOH.Presentation.AudioManager>().isActiveAndEnabled);
            var seen = new HashSet<string>();
            for (int i = 0; i < setup.Guilds.Count; i++)
            {
                Key("NextOpponent").onClick.Invoke();
                var match = setup.BuildMatchSetup();
                Assert.AreSame(initial.PlayerGuild, match.PlayerGuild);
                Assert.AreSame(initial.OpponentPath, match.OpponentPath);
                Assert.AreSame(initial.Terrain, match.Terrain);
                Assert.AreEqual(match.OpponentGuild.GuildType, stage.CurrentOpponentGuildType);
                Assert.AreEqual("AAOH/Preview/DuelistShift", actor.sharedMaterial.shader.name);
                seen.Add(match.OpponentGuild.GuildName);
                yield return null;
            }
            Assert.AreEqual(5, seen.Count);
            Assert.AreSame(initial.OpponentGuild, setup.BuildMatchSetup().OpponentGuild);
            Key("PreviousOpponent").onClick.Invoke();
            var selected = setup.BuildMatchSetup().OpponentGuild;
            Assert.AreNotSame(initial.OpponentGuild, selected);
            seen.Clear();
            var title = GameObject.Find("QuickGuildName").GetComponent<TMP_Text>();
            for (int i = 0; i < setup.Terrains.Count; i++)
            {
                Key("QuickNextGuildBtn").onClick.Invoke();
                yield return new WaitForSecondsRealtime(.55f);
                var match = setup.BuildMatchSetup();
                Assert.AreSame(initial.PlayerGuild, match.PlayerGuild);
                Assert.AreSame(initial.PlayerPath, match.PlayerPath);
                Assert.AreSame(selected, match.OpponentGuild);
                Assert.AreSame(match.Terrain, stage.CurrentTerrain);
                Assert.AreEqual(match.Terrain.DisplayName.ToUpperInvariant(), title.text);
                seen.Add(title.text);
            }
            Assert.AreEqual(10, seen.Count);
            Assert.AreSame(material, actor.sharedMaterial);
            Assert.AreSame(initial.Terrain, stage.CurrentTerrain);
            var expected = setup.PreviewTerrain(-1);
            Key("QuickPrevGuildBtn").onClick.Invoke();
            Key("QuickPrevGuildBtn").onClick.Invoke();
            Key("QuickNextGuildBtn").onClick.Invoke();
            Key("QuickStartBattleBtn").onClick.Invoke();
            yield return new WaitForSecondsRealtime(.6f);
            Assert.AreSame(expected, stage.CurrentTerrain);
            Assert.AreSame(setup.BuildMatchSetup().Terrain, stage.CurrentTerrain);
            Assert.IsNull(GameObject.Find("NextOpponent"));
        }
    }
}
