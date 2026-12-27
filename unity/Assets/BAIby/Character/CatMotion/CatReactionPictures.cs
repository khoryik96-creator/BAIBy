using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace BAIby.Character
{
    // Fetches the painted reactions of the cat in the room (CatReactionPack), as CatWalk fetches its side view: they are about
    // 1 MB a cat, so they are not in the build. The Editor reads them from the repository's art folder.
    internal sealed class CatReactionPictures
    {
        // Pinned to the commit that added them (art/cat-swats).
        public const string Base =
            "https://raw.githubusercontent.com/khoryik96-creator/BAIBy/baf7171546382c72bd29604b7db5d9abc6ee467a/art/cat-swats/";

        // The last one is kept: it is the same for every coat and age.
        private static string heldFile;
        private static CatReactionPack held;

        private readonly MonoBehaviour host;
        private readonly Action arrived;
        private string wanted;
        private Coroutine loading;

        // `whenThere`: called when the pack that was asked for has come.
        public CatReactionPictures(MonoBehaviour host, Action whenThere) => (this.host, arrived) = (host, whenThere);

        // The pack of the cat in the room, or null while it is not here.
        public CatReactionPack Pack => wanted != null && wanted == heldFile ? held : null;

        // Asks for a pack (CatReactionPack.FileOf), or for none with null.
        public void Want(string file)
        {
            if (file == wanted)
                return;
            Pause();
            wanted = file;
            Resume();
        }

        // The host is going inactive, which stops its coroutines.
        public void Pause()
        {
            if (loading != null)
                host.StopCoroutine(loading);
            loading = null;
        }

        // Starts what was asked for and has not come.
        public void Resume()
        {
            if (wanted != null && Pack == null && loading == null && host.isActiveAndEnabled)
                loading = host.StartCoroutine(Load(wanted));
        }

        private IEnumerator Load(string file)
        {
            byte[] bytes = null;
#if UNITY_EDITOR
            var local = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../../art/cat-swats", file));
            if (System.IO.File.Exists(local))
                bytes = System.IO.File.ReadAllBytes(local);
#endif
            if (bytes == null)
                using (var request = UnityWebRequest.Get(Base + file))
                {
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success)
                        bytes = request.downloadHandler.data;
                    else
                        Debug.LogWarning("The reactions " + file + " could not be fetched: " + request.error);
                }

            loading = null;
            if (bytes == null)
                yield break;
            try
            {
                (held, heldFile) = (CatReactionPack.Read(bytes), file);
            }
            catch (System.IO.InvalidDataException exception)
            {
                Debug.LogWarning("The reactions " + file + " could not be used: " + exception.Message);
                yield break;
            }

            arrived();
        }
    }
}
