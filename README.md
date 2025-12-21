# MGCoroutines (Unity)

一个用于 **Unity** 的轻量级协程管理模块，  
提供 **按类别统一管理协程生命周期** 的能力，支持启动、停止、快进、挂起与恢复等操作。

> 本模块从个人 Unity 框架中独立拆分，仅包含协程管理相关功能。

---

## 特性

- **协程分类管理**
  - 协程可按 *类型名* 或 *自定义 Key* 自动归类
- **完整生命周期控制**
  - Start / Stop
  - Suspend / Resume
  - FastForward（无视yiled return等待强制推进到结束）
- **支持协程嵌套**
  - 自动递归处理子协程（停止 / 快进时）
- **运行态调试辅助**
  - 可输出当前所有运行中的协程与分类信息
- **无需继承 MonoBehaviour**
  - 通过独立调度器统一管理

---

## 包含内容

该仓库仅包含协程管理模块，由以下文件组成：

- `CoroutineManager.cs`
- `MGCoroutine.cs`
- `MGCoroutineScheduler.cs`
- `MGYieldInstructionBase.cs`

> 本模块依赖 Unity 运行环境，不适用于纯 C# 项目。

---

##  快速使用

### 启动协程
```csharp
IEnumerator MyRoutine()
{
    yield return new MGWaitForSeconds(1f);
    Debug.Log("Done");
}

MGCorotine handle = CoroutineManager.StartCoroutine(MyRoutine());
```

### 使用自定义分类 Key
```csharp
CoroutineManager.StartCoroutine(MyRoutine(), "Loading");
```

### 停止协程
```csharp
CoroutineManager.StopCoroutine(handle);
CoroutineManager.StopAllCoroutines();
```

### 停止某一类别的所有协程（下面的功能同理）
```csharp
CoroutineManager.StopAllCategoryCoroutines("Loading");
```

### 快进协程（直接执行到结束）
```csharp
CoroutineManager.FastForwardCoroutine(handle);
CoroutineManager.FastForwardAllCategoryCoroutines("Loading");
CoroutineManager.FastForwardAllCoroutines();
```

### 挂起 / 恢复协程
```csharp
CoroutineManager.SuspendCoroutine(handle);
CoroutineManager.ResumeCoroutine(handle);

CoroutineManager.SuspendAllCategoryCoroutines("Loading");
CoroutineManager.ResumeAllCategoryCoroutines("Loading");

CoroutineManager.SuspendAllCoroutines();
CoroutineManager.ResumeAllCoroutines();
```

### 是否存在某个类别的协程
```csharp
bool running = CoroutineManager.IsCategoryRunning("Loading");
```

### 输出当前运行中的协程信息（调试用）
```csharp
CoroutineManager.ShowCoroutines();
```

---

## 设计说明

- 协程以 MGCoroutine 作为控制句柄，而非 Unity 原生 Coroutine
- 所有协程均由统一的调度器 MGCoroutineScheduler 管理模块内部维护：
  - 协程 → 分类 Key 的反向映射
  - 分类 Key → 协程列表的正向映射
  - 协程结束、停止、快进时会自动清理引用，避免泄漏

---

## 许可证（License）

MIT License
你可以自由使用、修改、分发本模块，但请保留原作者署名。