#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using System.Collections;
using NUnit.Framework;
using Sentinal.Tests;
using Sentinal.UGui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Sentinal.UGui.Tests
{
    public sealed class UGuiViewTests : SentinalInputFixture
    {
        [UnityTest]
        public IEnumerator UGuiViewHostManagesActivationFocusMemoryAndSelectNothing()
        {
            GameObject esObject = Track(new GameObject("TestEventSystem"));
            EventSystem es = esObject.AddComponent<EventSystem>();
            yield return null;

            GameObject viewObj = CreateObject("Menu");
            SentinalView view = viewObj.AddComponent<SentinalView>();
            SetLayer(view, Low);
            UGuiViewHost host = viewObj.AddComponent<UGuiViewHost>();

            GameObject firstBtn = Track(new GameObject("FirstButton"));
            firstBtn.transform.SetParent(viewObj.transform, false);
            firstBtn.AddComponent<Button>();

            GameObject secondBtn = Track(new GameObject("SecondButton"));
            secondBtn.transform.SetParent(viewObj.transform, false);
            secondBtn.AddComponent<Button>();

            host.SetFirstSelected(firstBtn, selectImmediately: false);

            Assert.That(host.UsesGameObjectActivation, Is.True);
            Assert.That(view.Open(), Is.True);
            yield return null;

            Assert.That(viewObj.activeSelf, Is.True);
            Assert.That(es.currentSelectedGameObject, Is.EqualTo(firstBtn));
            Assert.That(host.HasFocusedElement, Is.True);

            es.SetSelectedGameObject(secondBtn);
            yield return null;

            GameObject coverObj = CreateObject("Cover");
            SentinalView cover = coverObj.AddComponent<SentinalView>();
            SetLayer(cover, High);
            coverObj.AddComponent<UGuiViewHost>();

            Assert.That(cover.Open(), Is.True);
            yield return null;
            cover.Close();
            yield return null;

            Assert.That(
                es.currentSelectedGameObject,
                Is.EqualTo(secondBtn),
                "UGuiViewHost should restore the remembered selection when regaining focus."
            );

            view.SelectNothing = true;
            yield return null;
            Assert.That(es.currentSelectedGameObject, Is.Null);
            Assert.That(host.HasFocusedElement, Is.False);

            view.Close();
            yield return null;
            Assert.That(viewObj.activeSelf, Is.False);
        }
    }
}
#endif
