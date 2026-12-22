namespace Unitween
{
    /// <summary>Фаза UniTask PlayerLoop или явный вызов Tween.ManualUpdate.</summary>
    public enum TweenUpdate { Update, LateUpdate, FixedUpdate, Manual }

    /// <summary>Число проходов задаётся отдельно. В режиме Yoyo один проход соответствует одному направлению.</summary>
    public enum LoopMode { Restart, Yoyo, Incremental }

    /// <summary>Что делать с анимацией при отмене UniTask. Само ожидание во всех режимах отменяется.</summary>
    public enum CancelMode { Kill, Complete, CancelWait, CompleteWithCallbacks }

    /// <summary>Реакция на уничтожение или отключение владельца.</summary>
    public enum LinkMode { KillOnDestroy, KillOnDisable, PauseOnDisable }
}
