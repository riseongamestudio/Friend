# Friend state

`FriendState.Access` is separate from the Auth session. Account invalidation clears friend data and derived images. Queries are main-thread owned and never reuse a cursor after reload or account change.

Native work remains serialized until completion. Cancellation releases the caller wait without publishing stale data. Callers receive the original platform error or an explicit unsupported result.
