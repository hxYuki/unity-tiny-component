> [!NOTE]
> [Unity C# Patch](https://github.com/kandreyc/unity-csharp-patch) is included.

## Usage

Defining components

```csharp
struct MouseDown : IComponent
{
    public Vector3 Position;

    // Override default implementation for inspector
    string IComponent.Show()
    {
        return $"{GetType().Name} at {Position}";
    }
}

struct CastResult : IComponent
{
    public Vector2 castStart;
    public Vector2 castEnd;

    public Vector2 hitPoint;
    public Vector2 hitNormal;
    public float distance;
}

```

Inherit `EntityBase` for your base class

```csharp
public class DragRayCaster : EntityBase
{
  // ...
}
```

Deal with your components

```csharp
// Variants for `Add` overriding the old component
AddOverride(new MouseDown { Position = downPos });

// Pattern matching on a component, use `Has` to check existence
if (Try<MouseDown>() is { } down){
// ...
}

// To remove
Remove<MouseDown>();

```

<details>
<summary>
  Example
</summary>

```csharp
public class DragRayCaster : EntityBase
{
    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            var mousePos = Input.mousePosition;
            var downPos =
                Camera.main.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, Camera.main.nearClipPlane));

            AddOverride(new MouseDown { Position = downPos });
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (Try<MouseDown>() is { } down)
            {
                var upPos = Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y,
                    Camera.main.nearClipPlane));

                
                var hit = Physics2D.Linecast(down.Position, upPos);
                AddOverride(new CastResult
                {
                    hitPoint = hit.point,
                    hitNormal = hit.normal,
                    castEnd = upPos,
                    castStart = down.Position,
                    distance = hit.distance
                });
                Remove<MouseDown>();
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (Try<CastResult>() is { } castResult)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(castResult.castStart, castResult.castEnd);

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(castResult.hitPoint, 0.1f);
            Gizmos.DrawLine(castResult.hitPoint, castResult.hitPoint + castResult.hitNormal * castResult.distance);
            Gizmos.color = Color.blue;
        }
    }
}

```

</details>
