#if UNITY_EDITOR
// The native test assembly exercises the same narrowly scoped transaction and
// enrollment helpers as the isolated runner, without publishing runtime APIs.
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EditModeTests")]
#endif
