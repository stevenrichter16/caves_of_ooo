from unittest.mock import Mock, patch
from player_sim.storage import Refused
from sixway import export_wait, launcher, service
from test_six_budget import Stores
from sixway.space import Capacity


class CompilerWait(Stores):
    def test_wait_for_verified_idle_only(self):
        with self.lock(True) as s, patch.object(export_wait.time, "sleep") as sleep:
            c = Capacity(s)
            guard = Mock(side_effect=[Refused("build artifacts may still be open"), None])
            original = launcher.guard_workers
            export_wait.wait_idle(guard, s, s.home, c, float("inf"))
            self.assertEqual(guard.call_count, 2)
            sleep.assert_called_once()
            with self.assertRaises(Refused), export_wait.compiler_barrier(c):
                export_wait.wait_idle(Mock(side_effect=Refused("active lease")), s, s.home, c, 0)
            self.assertIs(original, launcher.guard_workers)
            with self.assertRaises(Refused):
                export_wait.wait_idle(
                    Mock(side_effect=Refused("build artifacts may still be open")), s, s.home, c, 0
                )
            with self.assertRaises(Refused):
                export_wait.unused_pair(s)

    def test_occupied_local_port(self):
        with (
            self.lock(True) as s,
            patch.object(service, "installed"),
            patch.object(service, "listeners", return_value={124}),
            patch.object(service.subprocess, "Popen") as spawn,
        ):
            with self.assertRaises(Refused), service.server(s, Capacity(s)):
                self.fail()
            spawn.assert_not_called()
