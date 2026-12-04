// Headless re-implementation of Terraria.NPC.AI aiStyle 51 (Plantera body, phase 1 chase) and 52 (hooks) from the decompiled tML 1.4.4.9 code,
// to measure whether scaling the hooks' movement (CounterKit.Slow on 263, position pulled back by (1 - scale) * velocity) also slows the body.
using System.Numerics;

static class Sim
{
	class Hook
	{
		public Vector2 Pos, Vel, Target;
		public float Timer; // localAI[0]
		public bool HasTarget; // ai[0] != 0
	}

	static (double dist, double near300, double speed, double hookDist) Run(int seed, float hookScale, bool expert, bool playerMoves, int phase)
	{
		var rand = new Random(seed);
		Vector2 player = new(0, 0);
		Vector2 wp = player;
		Vector2 body = new(300, -200), bvel = Vector2.Zero;
		var hooks = new Hook[3];
		for (int i = 0; i < 3; i++)
			hooks[i] = new Hook { Pos = body };
		double sumDist = 0, sumNear = 0, sumSpeed = 0, sumHook = 0;
		int n = 0;
		const int ticks = 36000;
		for (int t = 0; t < ticks; t++) {
			// player: runs between waypoints at 5 px per tick
			if (playerMoves) {
				if (Vector2.Distance(player, wp) < 8f)
					wp = new Vector2(rand.Next(-1500, 1501), rand.Next(-600, 601));
				Vector2 dir = wp - player;
				if (dir.Length() > 0)
					player += Vector2.Normalize(dir) * 5f;
			}

			// hooks (aiStyle 52)
			foreach (Hook h in hooks) {
				h.Timer -= 1f;
				if (phase >= 2)
					h.Timer -= 2f;
				if (h.Timer <= 0f && h.HasTarget) {
					foreach (Hook o in hooks)
						if (o != h && (o.Vel.X != 0f || o.Vel.Y != 0f))
							h.Timer = rand.Next(60, 300);
				}
				if (h.Timer <= 0f) {
					h.Timer = rand.Next(300, 600);
					bool ok = false;
					int tries = 0;
					while (!ok && tries <= 1000) {
						tries++;
						Vector2 center = h.HasTarget ? player : (player + body) / 2f;
						int range = 20 + (int)(100f * (tries / 1000f));
						Vector2 tile = new Vector2((int)(center.X / 16f) + rand.Next(-range, range + 1), (int)(center.Y / 16f) + rand.Next(-range, range + 1));
						if (rand.NextDouble() < 0.35) { // "solid tile" (about a third of the underground jungle around a player)
							ok = true;
							h.Target = tile * 16f - new Vector2(8, 8);
							h.HasTarget = true;
						}
					}
				}
				if (!h.HasTarget)
					continue;
				float speed = phase >= 2 ? 8f : 6f;
				if (expert) speed += 1f;
				if (expert && phase >= 2) speed += 1f;
				Vector2 d = h.Target - h.Pos;
				float dist = d.Length();
				h.Vel = dist < 12f + speed ? d : d / dist * speed;
				h.Pos += h.Vel * hookScale; // CounterKit.PostAI pulls the position back by (1 - scale) * velocity before vanilla adds it
			}

			// body (aiStyle 51), player in the jungle
			Vector2 c = Vector2.Zero;
			foreach (Hook h in hooks)
				c += h.Pos;
			c /= 3f;
			float cap = phase >= 2 ? 5f : 2.5f, acc = phase >= 2 ? 0.05f : 0.025f;
			if (expert) { cap += 1f; cap *= 1.1f; acc += 0.01f; acc *= 1.1f; }
			Vector2 pd = player - c;
			float maxd = 500f + (expert ? 150f : 0f);
			float pl = pd.Length();
			if (pl >= maxd)
				pd *= maxd / pl;
			Vector2 tgt = c + pd;
			Vector2 want = tgt - body;
			float wl = want.Length();
			if (wl < cap)
				want = bvel;
			else
				want = want / wl * cap;
			if (bvel.X < want.X) { bvel.X += acc; if (bvel.X < 0f && want.X > 0f) bvel.X += acc * 2f; }
			else if (bvel.X > want.X) { bvel.X -= acc; if (bvel.X > 0f && want.X < 0f) bvel.X -= acc * 2f; }
			if (bvel.Y < want.Y) { bvel.Y += acc; if (bvel.Y < 0f && want.Y > 0f) bvel.Y += acc * 2f; }
			else if (bvel.Y > want.Y) { bvel.Y -= acc; if (bvel.Y > 0f && want.Y < 0f) bvel.Y -= acc * 2f; }
			body += bvel;

			if (t >= 600) {
				n++;
				double dd = Vector2.Distance(body, player);
				sumDist += dd;
				sumNear += dd < 300 ? 1 : 0;
				sumSpeed += bvel.Length();
				sumHook += (hooks[0].Pos - player).Length() / 3 + (hooks[1].Pos - player).Length() / 3 + (hooks[2].Pos - player).Length() / 3;
			}
		}
		return (sumDist / n, sumNear / n, sumSpeed / n, sumHook / n);
	}

	static void Main()
	{
		foreach (bool expert in new[] { false, true })
			foreach (int phase in new[] { 1, 2 })
				foreach (bool moves in new[] { true, false }) {
					Console.WriteLine($"expert={expert} phase={phase} playerMoves={moves}");
					foreach (float scale in new[] { 1f, 0.8f, 0.65f }) {
						double d = 0, near = 0, sp = 0, hd = 0;
						const int seeds = 12;
						for (int s = 0; s < seeds; s++) {
							var r = Run(1000 + s, scale, expert, moves, phase);
							d += r.dist; near += r.near300; sp += r.speed; hd += r.hookDist;
						}
						Console.WriteLine($"  hookScale={scale:0.00}  bodyToPlayer={d / seeds,7:0.0}px  within300={near / seeds * 100,5:0.0}%  bodySpeed={sp / seeds,5:0.000}px/tick  hooksToPlayer={hd / seeds,7:0.0}px");
					}
				}
	}
}
