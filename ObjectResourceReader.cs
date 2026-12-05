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
            List<int[]> objFaces = new List<int[]>();
            List<float[]> objNormals = new List<float[]>();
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

                    var lineClassifier = line.Substring(0, line.IndexOf(' '));
                    var lineData = line.Substring(line.IndexOf(' ')).Trim().Split(' ');

                    switch (lineClassifier)
                    {
                        case "v":
                            float[] vertex = new float[3];
                            for (int i = 0; i < vertex.Length; ++i)
                                vertex[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objVertices.Add(vertex);
                            break;
                        case "f":
                            int[] face = new int[3];
                            int[] normals = new int[3];
                            bool hadNormals = false;
                            for (int i = 0; i < face.Length; ++i) {
                                string[] tokens = lineData[i].Split("/");
                                face[i] = int.Parse(tokens[0], CultureInfo.InvariantCulture);
                                if (tokens.Length >= 3 && tokens[2].Length > 0) {
                                    normals[i] = int.Parse(tokens[2], CultureInfo.InvariantCulture);
                                    hadNormals = true;
                                }
                            }
                            objFaces.Add(face);
                            objFaceNormalIds.Add(hadNormals ? normals : null);
                            break;
                        case "vn":
                            float[] normal = new float[3];
                            for (int i = 0; i < normal.Length; ++i)
                                normal[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objNormals.Add(normal);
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

            foreach (var objFace in objFaces)
            {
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

            foreach (var normalIndexes in objFaceNormalIds) {
                if (normalIndexes != null) { 
                    
                }
            } 

            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            foreach (var vertexTransformation in vertexTransformations)
            {
                glVertices.Add(vertexTransformation.Coordinates.X);
                glVertices.Add(vertexTransformation.Coordinates.Y);
                glVertices.Add(vertexTransformation.Coordinates.Z);

                glVertices.Add(vertexTransformation.Normal.X);
                glVertices.Add(vertexTransformation.Normal.Y);
                glVertices.Add(vertexTransformation.Normal.Z);

                glColors.AddRange([1.0f, 0.0f, 0.0f, 1.0f]);
            }

            List<uint> glIndexArray = new List<uint>();
            foreach (var objFace in objFaces)
            {
                glIndexArray.Add((uint)(objFace[0] - 1));
                glIndexArray.Add((uint)(objFace[1] - 1));
                glIndexArray.Add((uint)(objFace[2] - 1));
            }

            return ModelObjectDescriptor.Create(Gl, glVertices.ToArray(), glColors.ToArray(), glIndexArray.ToArray());
        }
    }
}
