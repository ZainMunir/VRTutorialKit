using System.Collections;
using UnityEngine;

namespace ECDA.VRTutorialKit
{
    public class TestBeforeSceneChangeFunc : MonoBehaviour, IBeforeSceneChange
    {
        public IEnumerator OnBeforeSceneChange()
        {
            KitLog.Info(this, "running some logic before scene change...");
            yield return new WaitForSeconds(5f);
            KitLog.Info(this, "finished logic before scene change.");
        }
    }
}