using Silk.NET.Maths;
using Silk.NET.OpenGL;
using System.Globalization;

namespace GrafikaSzeminarium
{
    internal class ObjectResourceReader
    {
        public static ModelObjectDescriptor CreateObjectFromResource(GL Gl, string resourceName)
        {
            List<float[]> objVertices = new List<float[]>();
            List<float[]> objTextureCoords = new List<float[]>();
            List<float[]> objNormals = new List<float[]>();
            List<int[]> objFaces = new List<int[]>();
            List<int[]?> objFaceTextureIds = new List<int[]?>();
            List<int[]?> objFaceNormalIds = new List<int[]?>();

            string fullResourceName = typeof(ObjectResourceReader).Assembly.GetName().Name + ".Resources." + resourceName;
            using (var objStream = typeof(ObjectResourceReader).Assembly.GetManifestResourceStream(fullResourceName)
                ?? throw new InvalidOperationException($"Embedded resource '{fullResourceName}' not found."))
            using (var objReader = new StreamReader(objStream))
            {
                while (!objReader.EndOfStream)
                {
                    var line = objReader.ReadLine();

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var lineClassifier = parts[0];
                    var lineData = parts[1..];

                    switch (lineClassifier)
                    {
                        case "v":
                            float[] vertex = new float[3];
                            for (int i = 0; i < vertex.Length; ++i)
                                vertex[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objVertices.Add(vertex);
                            break;
                        case "vt":
                            float[] textureCoord = new float[lineData.Length];
                            for (int i = 0; i < textureCoord.Length; ++i)
                                textureCoord[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objTextureCoords.Add(textureCoord);
                            break;
                        case "vn":
                            float[] normal = new float[3];
                            for (int i = 0; i < normal.Length; ++i)
                                normal[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objNormals.Add(normal);
                            break;
                        case "f":
                            int[] face = new int[3];
                            int[] textures = new int[3];
                            int[] normals = new int[3];
                            bool hadTextures = false;
                            bool hadNormals = false;
                            for (int i = 0; i < face.Length; ++i)
                            {
                                string[] tokens = lineData[i].Split('/');
                                face[i] = int.Parse(tokens[0], CultureInfo.InvariantCulture);
                                if (tokens.Length >= 2 && tokens[1].Length > 0)
                                {
                                    textures[i] = int.Parse(tokens[1], CultureInfo.InvariantCulture);
                                    hadTextures = true;
                                }
                                if (tokens.Length >= 3 && tokens[2].Length > 0)
                                {
                                    normals[i] = int.Parse(tokens[2], CultureInfo.InvariantCulture);
                                    hadNormals = true;
                                }
                            }
                            objFaces.Add(face);
                            objFaceTextureIds.Add(hadTextures ? textures : null);
                            objFaceNormalIds.Add(hadNormals ? normals : null);
                            break;
                        default:
                            break;
                            //throw new Exception("Unhandled obj structure.");
                    }
                }
            }

            List<ObjVertexTransformationData> vertexTransformations = new List<ObjVertexTransformationData>();
            foreach (var objVertex in objVertices)
            {
                var transform = new ObjVertexTransformationData(
                    new Vector3D<float>(objVertex[0], objVertex[1], objVertex[2]),
                    Vector3D<float>.Zero,
                    0);

                vertexTransformations.Add(transform);
            }

            for (int faceIdx = 0; faceIdx < objFaces.Count; ++faceIdx)
            {
                if (objFaceNormalIds[faceIdx] != null)
                    continue;

                var objFace = objFaces[faceIdx];
                var a = vertexTransformations[objFace[0] - 1];
                var b = vertexTransformations[objFace[1] - 1];
                var c = vertexTransformations[objFace[2] - 1];

                var cross = Vector3D.Cross(b.Coordinates - a.Coordinates, c.Coordinates - a.Coordinates);
                if (cross.LengthSquared > 0)
                {
                    var normal = Vector3D.Normalize(cross);
                    a.UpdateNormalWithContributionFromAFace(normal);
                    b.UpdateNormalWithContributionFromAFace(normal);
                    c.UpdateNormalWithContributionFromAFace(normal);
                }
            }

            // Texture coordinates (objTextureCoords / objFaceTextureIds) are parsed above and ignored for now.
            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            List<uint> glIndexArray = new List<uint>();
            Dictionary<(int VertexIndex, int NormalIndex), uint> glVertexMap = new Dictionary<(int, int), uint>();
            uint nextGlVertexIndex = 0;

            for (int faceIdx = 0; faceIdx < objFaces.Count; ++faceIdx)
            {
                var objFace = objFaces[faceIdx];
                var faceNormalIds = objFaceNormalIds[faceIdx];

                for (int i = 0; i < objFace.Length; ++i)
                {
                    int vertexIndex = objFace[i];
                    int normalIndex = faceNormalIds != null ? faceNormalIds[i] : 0;

                    if (!glVertexMap.TryGetValue((vertexIndex, normalIndex), out uint glIndex))
                    {
                        var coords = objVertices[vertexIndex - 1];
                        Vector3D<float> normal;
                        if (normalIndex > 0)
                        {
                            var rawNormal = objNormals[normalIndex - 1];
                            normal = new Vector3D<float>(rawNormal[0], rawNormal[1], rawNormal[2]);
                            if (normal.LengthSquared > 0)
                            {
                                normal = Vector3D.Normalize(normal);
                            }
                        }
                        else
                        {
                            normal = vertexTransformations[vertexIndex - 1].Normal;
                        }

                        glVertices.Add(coords[0]);
                        glVertices.Add(coords[1]);
                        glVertices.Add(coords[2]);

                        glVertices.Add(normal.X);
                        glVertices.Add(normal.Y);
                        glVertices.Add(normal.Z);

                        glColors.AddRange([1.0f, 0.0f, 0.0f, 1.0f]);

                        glIndex = nextGlVertexIndex++;
                        glVertexMap[(vertexIndex, normalIndex)] = glIndex;
                    }

                    glIndexArray.Add(glIndex);
                }
            }

            return ModelObjectDescriptor.Create(Gl, glVertices.ToArray(), glColors.ToArray(), glIndexArray.ToArray());
        }
    }
}
