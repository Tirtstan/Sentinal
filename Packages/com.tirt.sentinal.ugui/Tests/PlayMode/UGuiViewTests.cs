using System.Collections;
using NUnit.Framework;
using Sentinal.Tests;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Sentinal.UGui.Tests
{
    public sealed class UGuiViewTests : SentinalInputFixture
    {
        private EventSystem eventSystem;

        [UnityTest]
        public IEnumerator UGuiSentinalViewManagesActivationFocusMemoryAndSelectNothing()
        {
            var esObj = new GameObject("EventSystem");
            eventSystem = esObj.AddComponent<EventSystem>();
            EventSystem.current = eventSystem;

            var viewObj = new GameObject("UGuiView");
            viewObj.SetActive(false);
            UGuiSentinalView view = viewObj.AddComponent<UGuiSentinalView>();
            SetLayer(view, Low);

            GameObject firstBtn = CreateButton("First", viewObj.transform);
            GameObject secondBtn = CreateButton("Second", viewObj.transform);
            view.FirstSelected = firstBtn;

            Assert.IsTrue(view.Open());
            yield return null;

            Assert.IsTrue(viewObj.activeSelf);
            Assert.AreSame(firstBtn, eventSystem.currentSelectedGameObject);

            // Change selection, open a covering view on High, then close cover -> remembered selection returns.
            eventSystem.SetSelectedGameObject(secondBtn);
            yield return null;

            var coverObj = new GameObject("CoverView");
            coverObj.SetActive(false);
            UGuiSentinalView cover = coverObj.AddComponent<UGuiSentinalView>();
            SetLayer(cover, High);

            Assert.IsTrue(cover.Open());
            yield return null;
            Assert.IsTrue(cover.IsCurrent());

            cover.Close();
            yield return null;
            Assert.IsFalse(coverObj.activeSelf);
            Assert.IsTrue(view.IsCurrent());
            Assert.AreSame(
                secondBtn,
                eventSystem.currentSelectedGameObject,
                "UGuiSentinalView should restore the remembered selection when regaining focus."
            );

            // SelectNothing clears selection while keeping the view focused.
            view.SelectNothing = true;
            yield return null;
            Assert.IsNull(eventSystem.currentSelectedGameObject);
            Assert.IsTrue(view.IsCurrent());

            Object.DestroyImmediate(viewObj);
            Object.DestroyImmediate(coverObj);
            Object.DestroyImmediate(esObj);
        }

        private static GameObject CreateButton(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Button));
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
