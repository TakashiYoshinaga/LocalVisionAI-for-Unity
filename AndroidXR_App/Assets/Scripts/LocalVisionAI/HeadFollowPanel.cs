// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Takashi Yoshinaga

using UnityEngine;

/// <summary>
/// Keeps a world-space panel in the lower part of the view. The panel stays put
/// while the head moves a little, so that its buttons can be aimed at and poked,
/// and glides back into place once the view has turned further than that.
/// </summary>
public sealed class HeadFollowPanel : MonoBehaviour
{
    [Tooltip("Position relative to the head, in meters: right, up, forward.")]
    [SerializeField] private Vector3 _offset = new(0f, -0.1f, 0.9f);
    [Tooltip("The panel starts moving once it is this far from its place, in meters.")]
    [SerializeField, Min(0f)] private float _deadZone = 0.08f;
    [SerializeField, Min(0.01f)] private float _smoothTime = 0.3f;

    private Transform _head;
    private Vector3 _velocity;
    private bool _moving;
    private bool _placed;

    private void LateUpdate()
    {
        if (_head == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }

            _head = mainCamera.transform;
        }

        // Head tracking reports the origin until its first pose arrives.
        if (_head.localPosition == Vector3.zero && !Application.isEditor)
        {
            return;
        }

        Vector3 target = _head.position + _head.rotation * _offset;
        float distance = Vector3.Distance(transform.position, target);

        if (!_placed)
        {
            transform.position = target;
            _placed = true;
        }
        else if (distance > _deadZone)
        {
            _moving = true;
        }
        else if (distance < 0.01f)
        {
            _moving = false;
        }

        if (_moving)
        {
            transform.position = Vector3.SmoothDamp(
                transform.position, target, ref _velocity, _smoothTime);
        }

        // A canvas is readable when its forward axis points away from the viewer.
        transform.rotation = Quaternion.LookRotation(transform.position - _head.position);
    }
}
