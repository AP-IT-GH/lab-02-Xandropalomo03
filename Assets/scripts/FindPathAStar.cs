using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class PathMarker
{
    public MapLocation location;
    public float G, H, F;
    public GameObject marker;
    public PathMarker parent;

    public PathMarker(MapLocation l, float g, float h, float f, GameObject m, PathMarker p)
    {
        location = l;
        G = g;
        H = h;
        F = f;
        marker = m;
        parent = p;
    }

    public override bool Equals(object obj)
    {
        if ((obj == null) || !this.GetType().Equals(obj.GetType()))
            return false;
        else
            return location.Equals(((PathMarker)obj).location);
    }
}

public class FindPathAStar : MonoBehaviour
{
    public Maze maze;
    public Material closedMaterial;
    public Material openMaterial;
    public GameObject start;
    public GameObject end;
    public GameObject pathP;

    PathMarker startNode;
    PathMarker goalNode;
    PathMarker lastPos;

    bool done = false;

    List<PathMarker> open = new List<PathMarker>();
    List<PathMarker> closed = new List<PathMarker>();

    List<PathMarker> path = new List<PathMarker>();

    void RemoveAllMarkers()
    {
        GameObject[] markers = GameObject.FindGameObjectsWithTag("marker");
        foreach (GameObject m in markers) Destroy(m);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) Destroy(player);

        GameObject goal = GameObject.FindGameObjectWithTag("Goal");
        if (goal != null) Destroy(goal);
    }

    void BeginSearch()
    {
        done = false;
        RemoveAllMarkers();

        open.Clear();
        closed.Clear();
        path.Clear();

        Vector3 startLocation = new Vector3(1 * maze.scale, 0.5f, 1 * maze.scale);
        startNode = new PathMarker(
            new MapLocation(1, 1),
            0, 0, 0,
            Instantiate(start, startLocation, Quaternion.identity),
            null
        );

        Vector3 endLocation = new Vector3(Random.Range(5, 8) * maze.scale, 0.5f, Random.Range(5, 8) * maze.scale);
        goalNode = new PathMarker(
            new MapLocation((int)(endLocation.x / maze.scale), (int)(endLocation.z / maze.scale)),
            0, 0, 0,
            Instantiate(end, endLocation, Quaternion.identity),
            null
        );

        open.Add(startNode);
        lastPos = startNode;

        StartCoroutine(Searching());
    }

    IEnumerator Searching()
    {
        while (!done && open.Count > 0)
        {
            Search(lastPos);
            yield return new WaitForSeconds(0.05f);
        }
    }

    void Search(PathMarker thisNode)
    {
        if (thisNode.location.Equals(goalNode.location))
        {
            done = true;
            ReconstructPath();
            StartCoroutine(MovePlayer());
            return;
        }

        foreach (MapLocation dir in maze.directions)
        {
            MapLocation neighbour = dir + thisNode.location;

            if (neighbour.x < 0 || neighbour.x >= maze.width || neighbour.z < 0 || neighbour.z >= maze.depth)
                continue;

            if (maze.map[neighbour.x, neighbour.z] == 1) continue;
            if (IsClosed(neighbour)) continue;

            float g = thisNode.G + 1f; // grid cost
            float h = Vector2.Distance(neighbour.ToVector(), goalNode.location.ToVector());
            float f = g + h;

            GameObject pathBlock = Instantiate(
                pathP,
                new Vector3(neighbour.x * maze.scale, 0.0f, neighbour.z * maze.scale),
                Quaternion.identity
            );

            pathBlock.GetComponent<Renderer>().material = openMaterial;

            if (!UpdateMarker(neighbour, g, h, f, thisNode))
            {
                open.Add(new PathMarker(neighbour, g, h, f, pathBlock, thisNode));
            }
        }

        open = open.OrderBy(p => p.F).ThenBy(p => p.H).ToList();
        PathMarker pm = open[0];
        open.RemoveAt(0);
        closed.Add(pm);

        pm.marker.GetComponent<Renderer>().material = closedMaterial;

        lastPos = pm;
    }

    bool UpdateMarker(MapLocation pos, float g, float h, float f, PathMarker parent)
    {
        foreach (PathMarker p in open)
        {
            if (p.location.Equals(pos))
            {
                if (g < p.G)
                {
                    p.G = g;
                    p.H = h;
                    p.F = f;
                    p.parent = parent;
                }
                return true;
            }
        }
        return false;
    }

    bool IsClosed(MapLocation marker)
    {
        foreach (PathMarker p in closed)
        {
            if (p.location.Equals(marker)) return true;
        }
        return false;
    }

    void ReconstructPath()
    {
        PathMarker current = lastPos;
        while (current != null)
        {
            path.Insert(0, current);
            current = current.parent;
        }
    }

    IEnumerator MovePlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        foreach (PathMarker p in path)
        {
            Vector3 pos = new Vector3(p.location.x * maze.scale, 0.5f, p.location.z * maze.scale);
            player.transform.position = pos;
            yield return new WaitForSeconds(1f);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            StopAllCoroutines();
            BeginSearch();
        }
    }
}
