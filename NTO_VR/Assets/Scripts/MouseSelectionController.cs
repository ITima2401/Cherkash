using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using Unity.Rendering;
using UnityEngine;
using UnityEngine.EventSystems;
using Ray = UnityEngine.Ray;
using Plane = UnityEngine.Plane;

public class MouseSelectionController : MonoBehaviour
{
    public Camera MainCamera;
    public ObjectInspectorPanel InspectorPanel; // Панель свойств выбранного объекта
    public GameObject SelectionOutlinePrefab;   // Префаб рамки/контура обводки (URP)

    [Header("Ограничения перемещения (Границы арены)")]
    public Vector2 ArenaMinXZ = new Vector2(-15f, -15f);
    public Vector2 ArenaMaxXZ = new Vector2(15f, 15f);
    [Tooltip("Если включено, объект двигается строго в горизонтальной плоскости (Y не меняется)")]
    public bool LockVerticalAxis = true;

    private MeshFilter _outlineMeshFilter;
    private Entity _selectedEntity = Entity.Null;
    private bool _isDragging;
    private Plane _dragPlane;
    private Vector3 _dragOffset;
    private float _lockedY;
    private GameObject _outlineInstance;

    void Start()
    {
        if (MainCamera == null) MainCamera = Camera.main;
        if (SelectionOutlinePrefab != null)
        {
            _outlineInstance = Instantiate(SelectionOutlinePrefab);
            if (_outlineInstance != null)
                _outlineMeshFilter = _outlineInstance.GetComponent<MeshFilter>();
            _outlineInstance.SetActive(false);
        }
    }

    void Update()
    {
        // Игнорируем клики по UI
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (Input.GetMouseButtonDown(0))
        {
            TrySelectEntity();
        }
        else if (Input.GetMouseButton(0) && _isDragging && _selectedEntity != Entity.Null)
        {
            DragEntity();
        }
        else if (Input.GetMouseButtonUp(0))
        {
            _isDragging = false;
        }
        HandleRotation();
        UpdateOutlineVisual();
    }

    private void TrySelectEntity()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated) return;

        var em = world.EntityManager;
        var physicsQuery = em.CreateEntityQuery(typeof(PhysicsWorldSingleton));
        if (physicsQuery.IsEmpty) { physicsQuery.Dispose(); return; }

        var collisionWorld = physicsQuery.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
        physicsQuery.Dispose();

        var filter = new CollisionFilter
        {
            BelongsTo = ~0u,
            CollidesWith = ~(1u << 2), // Игнорируем слой IgnoreRaycast
            GroupIndex = -1            // Игнорируем частицы
        };

        Ray ray = MainCamera.ScreenPointToRay(Input.mousePosition);
        var rayInput = new RaycastInput
        {
            Start = ray.origin,
            End = ray.origin + ray.direction * 200f,
            Filter = filter
        };

        if (collisionWorld.CastRay(rayInput, out var hit))
        {
            Entity hitEntity = hit.Entity;
            if (em.HasComponent<SelectableObject>(hitEntity))
            {
                SelectEntity(hitEntity, em);
                _isDragging = true;

                Vector3 objPos = em.GetComponentData<LocalTransform>(hitEntity).Position;
                _lockedY = objPos.y;

                // Выбираем плоскость перетаскивания: горизонтальную (пол) или перпендикулярную камере
                Vector3 planeNormal = LockVerticalAxis ? Vector3.up : -MainCamera.transform.forward;
                _dragPlane = new Plane(planeNormal, objPos);

                if (_dragPlane.Raycast(ray, out float enter))
                    _dragOffset = objPos - ray.GetPoint(enter);

                return;
            }
        }

        // Клик в пустоту — снимаем выделение
        Deselect();
    }

    private void HandleRotation()
    {
        if (_selectedEntity == Entity.Null) return;

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) < 0.01f) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated || !world.EntityManager.Exists(_selectedEntity))
            return;

        var currentRot = world.EntityManager.GetComponentData<LocalTransform>(_selectedEntity).Rotation;
        var nextRot = math.mul(
            currentRot,
            quaternion.RotateY(scroll * 0.15f));

        UICommandBridge.Issue(new CoreCommand
        {
            Type = CoreCommandType.RotateObject,
            Target = _selectedEntity,
            Vector = new float3(nextRot.value.x, nextRot.value.y, nextRot.value.z),
            ValueA = nextRot.value.w
        });
    }

    private void DragEntity()
    {
        Ray ray = MainCamera.ScreenPointToRay(Input.mousePosition);
        if (_dragPlane.Raycast(ray, out float enter))
        {
            // Ограничиваем дистанцию луча при скользящих углах камеры, чтобы объект не улетал в горизонт
            if (enter > 150f) return;

            Vector3 targetPos = ray.GetPoint(enter) + _dragOffset;

            // Жёстко ограничиваем координаты границами рабочей арены
            float clampedX = math.clamp(targetPos.x, ArenaMinXZ.x, ArenaMaxXZ.x);
            float clampedZ = math.clamp(targetPos.z, ArenaMinXZ.y, ArenaMaxXZ.y);
            float finalY = LockVerticalAxis ? _lockedY : targetPos.y;

            UICommandBridge.Issue(new CoreCommand
            {
                Type = CoreCommandType.MoveObject,
                Target = _selectedEntity,
                Vector = new float3(clampedX, finalY, clampedZ)
            });
        }
    }

    private void SelectEntity(Entity entity, EntityManager em)
    {
        _selectedEntity = entity;
        if (_outlineMeshFilter != null && em.HasComponent<MaterialMeshInfo>(entity))
        {
            var mmi = em.GetComponentData<MaterialMeshInfo>(entity);
            var rma = em.GetSharedComponentManaged<RenderMeshArray>(entity);
            _outlineMeshFilter.sharedMesh = rma.GetMesh(mmi);
        }
        if (InspectorPanel != null)
            InspectorPanel.BindEntity(entity, em);
    }

    private void Deselect()
    {
        _selectedEntity = Entity.Null;
        _isDragging = false;
        if (_outlineInstance != null) _outlineInstance.SetActive(false);
        if (InspectorPanel != null) InspectorPanel.Hide();
    }

    private void UpdateOutlineVisual()
    {
        if (_outlineInstance == null || _selectedEntity == Entity.Null) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null || !world.IsCreated || !world.EntityManager.Exists(_selectedEntity))
        {
            Deselect();
            return;
        }

        var em = world.EntityManager;
        if (em.HasComponent<LocalToWorld>(_selectedEntity))
        {
            var ltw = em.GetComponentData<LocalToWorld>(_selectedEntity);
            _outlineInstance.SetActive(true);
            _outlineInstance.transform.SetPositionAndRotation(ltw.Position, ltw.Rotation);

            float3 scale = new float3(
                math.length(ltw.Value.c0.xyz),
                math.length(ltw.Value.c1.xyz),
                math.length(ltw.Value.c2.xyz));
            _outlineInstance.transform.localScale = scale;
        }
    }

    // Визуализация границ перемещения в редакторе (Scene View)
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
        Vector3 center = new Vector3(
            (ArenaMinXZ.x + ArenaMaxXZ.x) * 0.5f,
            0f,
            (ArenaMinXZ.y + ArenaMaxXZ.y) * 0.5f);
        Vector3 size = new Vector3(
            ArenaMaxXZ.x - ArenaMinXZ.x,
            0.1f,
            ArenaMaxXZ.y - ArenaMinXZ.y);
        Gizmos.DrawWireCube(center, size);
    }
}
