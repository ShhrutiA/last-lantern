using UnityEngine;

public class InfiniteFloor : MonoBehaviour
{
    public Transform player;
    public GameObject chunkPrefab;
    public float chunkSize = 20f;

    private Transform[] chunks = new Transform[9];
    private Vector2Int lastPlayerChunk;

    void Start()
    {
        if (player == null || chunkPrefab == null) return;

        lastPlayerChunk = GetChunkCoord(player.position);
        int index = 0;

        // Spawn a 3x3 grid of chunks centered on the player
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector3 spawnPos = new Vector3(
                    (lastPlayerChunk.x + x) * chunkSize,
                    (lastPlayerChunk.y + y) * chunkSize,
                    0f
                );

                GameObject chunk = Instantiate(chunkPrefab, spawnPos, Quaternion.identity, transform);
                chunks[index] = chunk.transform;
                index++;
            }
        }
    }

    void Update()
    {
        if (player == null) return;

        Vector2Int currentChunk = GetChunkCoord(player.position);

        // Snap chunks only when the player crosses a chunk border
        if (currentChunk != lastPlayerChunk)
        {
            RepositionChunks(currentChunk);
            lastPlayerChunk = currentChunk;
        }
    }

    Vector2Int GetChunkCoord(Vector3 position)
    {
        int x = Mathf.RoundToInt(position.x / chunkSize);
        int y = Mathf.RoundToInt(position.y / chunkSize);
        return new Vector2Int(x, y);
    }

    void RepositionChunks(Vector2Int centerChunk)
    {
        float centerX = centerChunk.x * chunkSize;
        float centerY = centerChunk.y * chunkSize;
        float threshold = chunkSize * 1.5f;

        foreach (Transform chunk in chunks)
        {
            Vector3 pos = chunk.position;

            // Leapfrog chunks that fall behind horizontally
            while (pos.x - centerX < -threshold) pos.x += chunkSize * 3f;
            while (pos.x - centerX > threshold)  pos.x -= chunkSize * 3f;

            // Leapfrog chunks that fall behind vertically
            while (pos.y - centerY < -threshold) pos.y += chunkSize * 3f;
            while (pos.y - centerY > threshold)  pos.y -= chunkSize * 3f;

            chunk.position = pos;
        }
    }
}