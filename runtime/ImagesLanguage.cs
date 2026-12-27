using System;
using UnityEngine;

namespace OstraCN
{
    // Only scan on a language change. Inactive pages and the hidden pause
    // replacement still need to know which language to show when reopened.
    internal static class ImagesLanguage
    {
        internal static T[] Views<T>() where T:Component
        {
            return UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        }
        static void UpdateViews<T>(Action<T> refresh) where T:Component
        {
            foreach(var view in Views<T>()){
                if(!view)continue;
                try {refresh(view);}
                catch(Exception ex){Debug.LogWarning("OstraCN language "+typeof(T).Name+": "+ex.Message);}
            }
        }
        internal static void Refresh()
        {
            UpdateViews<MainMenu>(MenuButtons.Refresh);
            UpdateViews<ReaderFit>(view=>view.ApplyLanguage());
            UpdateViews<NavigationNote>(view=>view.Refresh());
            UpdateViews<StationSignView>(view=>view.ApplyLanguage());
            UpdateViews<PauseLabel>(view=>view.ApplyLanguage());
        }
    }
}
