using System.Collections;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class TestBeforeSceneChangeFunc : MonoBehaviour, IBeforeSceneChange
    {
        public IEnumerator OnBeforeSceneChange()
        {
            Debug.Log("[TestBeforeSceneChangeFunc] Running some logic before scene change...", this);
            yield return new WaitForSeconds(5f);
            Debug.Log("[TestBeforeSceneChangeFunc] Finished logic before scene change.", this);
        }
    }
}