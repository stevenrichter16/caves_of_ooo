from play_helpers import call

def current(name, **expected):
    state = call('current', name)
    for key, value in expected.items():
        assert state[key] == value, (name, key, state[key], value)
    print(name, {key: state[key] for key in ('zone', 'x', 'y', 'tick', 'hp', 'mode')}, flush=True)
    return state
