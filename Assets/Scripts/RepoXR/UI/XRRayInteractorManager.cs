using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

namespace RepoXR.UI
{
    public class XRRayInteractorManager : MonoBehaviour
    {
        [SerializeField] private XRRayInteractor leftInteractor;
        [SerializeField] private XRRayInteractor rightInteractor;
        [SerializeField] private XRInteractorLineVisual leftLineVisual;
        [SerializeField] private XRInteractorLineVisual rightLineVisual;
        [SerializeField] private LineRenderer leftLineRenderer;
        [SerializeField] private LineRenderer rightLineRenderer;

        private void Update()
        {
            var h = rightInteractor.uiScrollInput.inputActionReference.action.ReadValue<Vector2>();
            Debug.Log(h);
        }
    }
}