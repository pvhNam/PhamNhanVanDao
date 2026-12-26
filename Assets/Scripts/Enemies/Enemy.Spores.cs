using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Loài nổ bào tử (Nấm Yêu): lạch bạch tới sát người chơi, phồng mũ (vòng đỏ hiện quanh chân nó) rồi nổ tại chỗ. Đám mây bào
    /// tử ở lại một lúc; ai đứng trong mây thì nhiễm độc, bước ra ngoài thì độc tan nhanh. Lúc ngã xuống mũ
    /// cũng vỡ ra một đám.
    /// </summary>
    internal sealed partial class Enemy
    {
        // mây bung ra, tan đi trong chừng này giây; đứng trong mây thì cứ một nhịp lại nhiễm thêm
        private const float CloudGrow = 0.3f, CloudFade = 0.6f, CloudBeat = 0.4f, CloudPoison = 1.2f;
        private const int CloudGrowFrames = 3, CloudLoopFrames = 4, CloudFadeFrames = 3;

        private SpriteRenderer cloud, cloudFront;
        private Vector2 cloudAt;
        private float cloudBorn = float.NegativeInfinity, nextBreath;

        private float CloudAge => Time.time - cloudBorn;

        /// <summary>Mũ nấm vừa nổ hay vỡ: để lại đám mây ở chỗ này.</summary>
        private void LeaveCloud()
        {
            cloudAt = feet;
            cloudBorn = Time.time;
            nextBreath = Time.time + CloudGrow;
        }

        private void DriftSpores()
        {
            if (!kind.Bursts || CloudAge > kind.sporeSeconds || Time.time < nextBreath)
                return;
            nextBreath = Time.time + CloudBeat;
            var hero = pack.Hero;
            // nhảy lên thì vẫn ở trong mây, bay cao mới thoát (khi đó bầy cũng không còn thấy)
            if (hero != null && pack.Visible && ((Vector2)hero.transform.position - cloudAt).magnitude <= kind.biteRadius)
                HeroHealth.Of(hero).Poison(kind.poisonPerSecond, CloudPoison, kind.title);
        }

        private void DrawSpores()
        {
            if (!kind.Bursts)
                return;
            float age = CloudAge, left = kind.sporeSeconds + CloudFade - age;
            if (cloud == null)
            {
                if (left <= 0f)
                    return;
                cloud = NewSprite("Mây bào tử", null, body.sharedMaterial);
                cloudFront = NewSprite("Mây bào tử • trước", null, body.sharedMaterial);
            }
            cloud.enabled = cloudFront.enabled = left > 0f;
            if (left <= 0f)
                return;
            int frame = age < CloudGrow ? (int)(age / CloudGrow * CloudGrowFrames)
                : left < CloudFade ? CloudGrowFrames + CloudLoopFrames + Mathf.Min(CloudFadeFrames - 1, (int)((1f - left / CloudFade) * CloudFadeFrames))
                : CloudGrowFrames + (int)(age * 6f) % CloudLoopFrames;
            // hình vẽ nhìn từ camera: kéo về phía camera cho nửa gần không chìm xuống đất
            Vector3 at = TongMonView.GroundPoint(cloudAt) + new Vector3(0f, 0f, -1.9f);
            cloud.sprite = sheet.Get(EnemySheet.Cloud, 0, frame).Sprite;
            cloudFront.sprite = sheet.Get(EnemySheet.CloudFront, 0, frame).Sprite;
            cloud.transform.SetPositionAndRotation(at, TongMonView.FacingCamera);
            cloudFront.transform.SetPositionAndRotation(at, TongMonView.FacingCamera);
            cloud.sortingOrder = order - 2;
            cloudFront.sortingOrder = order + 5;
            Color ink = Color.Lerp(ShadeTint, Color.white, Mathf.Lerp(sunNow, 1f, sky != null ? sky.Darkness : 0f));
            cloud.color = cloudFront.color = ink;
        }
    }
}
