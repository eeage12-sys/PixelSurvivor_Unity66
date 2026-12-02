using UnityEngine;
namespace PixelSurvivor
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Enemy : MonoBehaviour
    {
        const float RegularVisualScale=0.72f;
        const float EliteVisualScale=0.88f;
        const float BossVisualScale=2.8f;
        [SerializeField, Min(1)] float hp = 20;
        [SerializeField, Min(0)] float moveSpeed = 2;
        [SerializeField, Min(0)] float contactDamage = 10;
        [SerializeField, Min(0.01f)] float radius = 0.38f;
        [SerializeField] ExperienceGem gemPrefab;
        [SerializeField] Sprite appearanceOverride;
        [SerializeField] Sprite eliteAppearanceOverride;
        GameManager game;
        EnemySpawner spawner;
        SpriteRenderer visual;
        EnemyTactics tactics;
        HitFeedbackVisual feedback;
        float flash;
        float lastVfxTime=-1f;
        Vector2 rushDirection;
        float rushTime;
        Color tint=Color.white;
        Vector3 visualScale;
        public bool IsElite {get;private set;}
        public bool IsBoss {get;private set;}
        public bool IsFinalBoss {get;private set;}
        public void ConfigureEncounter(float healthScale,float speedScale,float damageScale,bool elite,bool boss,bool final)
        {
            hp*=Mathf.Max(0.1f,healthScale);CurrentHP=hp;moveSpeed*=Mathf.Max(0.1f,speedScale);contactDamage*=Mathf.Max(0.1f,damageScale);
            IsElite=elite;IsBoss=boss;IsFinalBoss=final;
            float size=boss?BossVisualScale:elite?EliteVisualScale:RegularVisualScale;
            if(elite && eliteAppearanceOverride!=null && visual.sprite!=null)
            {
                float regularExtent=Mathf.Max(visual.sprite.bounds.size.x,visual.sprite.bounds.size.y);
                float eliteExtent=Mathf.Max(eliteAppearanceOverride.bounds.size.x,eliteAppearanceOverride.bounds.size.y);
                if(eliteExtent>0)size*=regularExtent/eliteExtent;
            }
            transform.localScale=Vector3.one*size;
            radius*=boss?BossVisualScale:elite?EliteVisualScale:RegularVisualScale;
            visualScale=transform.localScale;
            if(appearanceOverride==null && boss && RedesignedSprites.Monster(3)!=null) visual.sprite=RedesignedSprites.Monster(3);
            else if(elite && eliteAppearanceOverride!=null) visual.sprite=eliteAppearanceOverride;
            tint=boss ? new Color(1,0.45f,0.45f) : elite ? new Color(0.45f,1,0.85f) : tint;
            if(appearanceOverride!=null || eliteAppearanceOverride!=null || (boss && RedesignedSprites.Monster(3)!=null)) tint=Color.white;
            visual.color=tint;
        }
        public void Knockback(Vector2 direction,float force)
        {
            if(!IsAlive)return;
            Vector2 from=transform.position;Vector2 to=from+direction.normalized*force*(IsBoss?0.1f:1);
            if(game.Campaign!=null)to=game.Campaign.Supports.ResolveMove(from,to,radius);
            if(game.Campaign!=null)to=game.Campaign.Terrain.ResolveMove(from,to,radius);
            transform.position=to;
        }
        public bool IsAlive { get; private set; }
        public float CurrentHP { get; private set; }
        public float Radius => radius;
        public float MaxHP => hp;
        public float MoveSpeed => moveSpeed;
        public float ContactDamage => contactDamage;
        public bool IsRushing => rushTime>0;
        public void SetRush(Vector2 direction,float duration)
        {rushDirection=direction.normalized;rushTime=Mathf.Max(0,duration);}
        public void ConfigureStats(float health, float speed, float damage, float hitRadius)
        { hp = Mathf.Max(1, health); moveSpeed = Mathf.Max(0, speed); contactDamage = Mathf.Max(0, damage); radius = Mathf.Max(0.01f, hitRadius); }
        public ExperienceGem GemPrefab => gemPrefab;
        public Sprite EliteAppearance => eliteAppearanceOverride;
        public void SetGem(ExperienceGem prefab) => gemPrefab = prefab;
        public void SetAppearance(Sprite sprite) => appearanceOverride = sprite;
        public void SetEliteAppearance(Sprite sprite) => eliteAppearanceOverride = sprite;
        public void Initialize(GameManager owner, EnemySpawner source)
        {
            game = owner; spawner = source; CurrentHP = hp; IsAlive = true;
            visual = GetComponent<SpriteRenderer>(); visualScale = transform.localScale;
            int kind=name.Contains("Moth")?1:name.Contains("Beetle")?2:0;
            var redesigned=appearanceOverride!=null?appearanceOverride:RedesignedSprites.Monster(kind);
            if(redesigned!=null) visual.sprite=redesigned;
            tactics=GetComponent<EnemyTactics>();
            if(tactics!=null)tactics.Initialize(owner,this);
            feedback=GetComponent<HitFeedbackVisual>();
            if(feedback==null)feedback=gameObject.AddComponent<HitFeedbackVisual>();
            bool airborne=name.Contains("Moth") || name.Contains("Firefly") || name.Contains("Bat") ||
                name.Contains("Wraith") || name.Contains("Kestrel") || name.Contains("WindLeaf") || name.Contains("Cicada");
            feedback.ConfigureMotion(airborne);
        }
        void Update()
        {
            if (game == null || !game.IsPlaying || !IsAlive) return;
            Vector2 offset = game.Player.transform.position - transform.position;
            Vector2 velocity;
            if(rushTime>0)
            {velocity=rushDirection*moveSpeed;rushTime=Mathf.Max(0,rushTime-Time.deltaTime);}
            else velocity=tactics!=null?tactics.Velocity(offset,moveSpeed,contactDamage,Time.deltaTime):offset.normalized*moveSpeed;
            // Separate only enemies in adjacent spatial cells; this stays bounded as waves grow.
            Vector2 separation = Vector2.zero;
            int cellX=spawner.SeparationCell(transform.position.x),cellY=spawner.SeparationCell(transform.position.y);
            for(int x=cellX-1;x<=cellX+1;x++)for(int y=cellY-1;y<=cellY+1;y++)
            {
                var cell=spawner.NearbyCell(x,y);
                if(cell==null)continue;
                foreach(Enemy other in cell)
                {
                    if(other==this || other==null || !other.IsAlive)continue;
                    Vector2 away=transform.position-other.transform.position;
                    float sqr=away.sqrMagnitude;
                    if(sqr>0.0001f && sqr<0.49f)separation+=away.normalized*(0.7f-Mathf.Sqrt(sqr));
                }
            }
            if(tactics==null || !tactics.IsCommitting)
                velocity += Vector2.ClampMagnitude(separation * 2, moveSpeed * 0.65f);
            Vector2 from=transform.position,to=from+velocity*Time.deltaTime;
            if(game.Campaign!=null)to=game.Campaign.Supports.ResolveMove(from,to,radius);
            if(game.Campaign!=null)
            {
                Vector2 resolved=game.Campaign.Terrain.ResolveMove(from,to,radius);
                if((resolved-from).sqrMagnitude<0.0001f && velocity.sqrMagnitude>0.001f)
                {
                    Vector2 tangent=new Vector2(-velocity.y,velocity.x).normalized*moveSpeed*Time.deltaTime;
                    resolved=game.Campaign.Terrain.ResolveMove(from,from+tangent,radius);
                }
                to=resolved;
            }
            transform.position=to;
            feedback.Move((to-from)/Mathf.Max(Time.deltaTime,.0001f),Time.deltaTime);
            float reach = radius + game.Player.Radius;
            if (((Vector2)(game.Player.transform.position - transform.position)).sqrMagnitude <= reach * reach)
                game.Health.TakeDamage(contactDamage);
            flash = Mathf.Max(0, flash - Time.deltaTime);
            visual.color = flash > 0 ? new Color(1, 0.18f, 0.2f) : tint;
            transform.localScale = visualScale * (flash > 0 ? 1.07f : 1f);
        }
        public void TakeDamage(float amount,Color? impactColor=null,bool critical=false)
        {
            if (!IsAlive || game == null || !game.IsPlaying || amount <= 0) return;
            CombatDamageNumber.Show(game,transform.position,radius,amount,critical);
            CurrentHP = Mathf.Max(0, CurrentHP - amount); flash = 0.16f;
            feedback.Play(.16f,IsBoss?.085f:.12f,new Color(1f,.1f,.16f));
            CombatAudio.Hit(CurrentHP <= 0);
            if(CurrentHP<=0 || Time.time-lastVfxTime>=0.12f)
            { CombatVfx.Hit(game,transform.position,radius,CurrentHP<=0,IsBoss || IsElite,impactColor);lastVfxTime=Time.time; }
            if (CurrentHP > 0) return;
            IsAlive = false; // Guard against double kills/drop in the same frame.
            game.RegisterKill();
            if (gemPrefab != null)
            {
                Vector2 position = game.Bounds.Clamp(transform.position, 0.2f);
                ExperienceGem gem = Instantiate(gemPrefab, position, Quaternion.identity, game.RuntimeRoot);
                gem.Initialize(game);
                if(game.Campaign!=null)gem.SetExperience(IsBoss?30:IsElite?8:1);
            }
            if(game.Campaign!=null)game.Campaign.Stage.EnemyDied(this,game.Bounds.Clamp(transform.position,0.2f));
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        void OnDisable() { IsAlive = false; if (spawner != null) spawner.Unregister(this); }
    }
}
