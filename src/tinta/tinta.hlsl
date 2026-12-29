// Tinta: fluido incompressível (velocidade em grade baixa) levando um corante em resolução cheia.
cbuffer C : register(b0)
{
    float2 Sim; float2 Cor;            // tamanhos das grades
    float Dt; float Prop; float Tempo; float Giro;
    float Volta; float Vento; int N; float _c;
    float2 Semente; float Letras; float Perda;
    float4 Lente; float4 Curva;        // gota de vidro, em pontos da tela: centro e metades; raio, barriga x, barriga y, presença
    float4 Modo;                       // noite, papel, fumaça, mercúrio: os pesos passam de um para o outro
    float4 Bossa;                      // onde a gota incha sob o mouse: deslocamento, altura, largura
};
struct Gota { float2 p; float2 v; float r; float tinta; float valor; float _; };
StructuredBuffer<Gota> Gotas : register(t4);
Texture2D<float2> Vel : register(t0);
Texture2D<float> A : register(t1);     // corante, pressão ou giro
Texture2D<float> B : register(t2);     // base, divergência
Texture2D<float2> Letra : register(t3);
SamplerState L : register(s0);
RWTexture2D<float2> SaiV : register(u0);
RWTexture2D<float> Sai : register(u1);

float h21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float ruido(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + 1), f.x), f.y); }
// Vento sem divergência: a água nunca fica totalmente parada.
float2 brisa(float2 p) { const float e = .05; float t = Tempo * .05; float2 q = p * 2.2 + Semente + t;
    return float2(ruido(q + float2(0, e)) - ruido(q - float2(0, e)), ruido(q - float2(e, 0)) - ruido(q + float2(e, 0))) / (2 * e); }

float cubica(Texture2D<float> t, float2 uv, float2 tam)
{
    float2 p = uv * tam - .5, i = floor(p), f = p - i;
    float2 w0 = f * (-.5 + f * (1 - .5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (.5 + f * (2 - 1.5 * f)), w3 = f * f * (-.5 + .5 * f), w12 = w1 + w2;
    float2 a = (i - .5) / tam, b = (i + .5 + w2 / w12) / tam, c = (i + 2.5) / tam;
    float r = t.SampleLevel(L, float2(b.x, a.y), 0) * w12.x * w0.y + t.SampleLevel(L, float2(a.x, b.y), 0) * w0.x * w12.y + t.SampleLevel(L, b, 0) * w12.x * w12.y
            + t.SampleLevel(L, float2(c.x, b.y), 0) * w3.x * w12.y + t.SampleLevel(L, float2(b.x, c.y), 0) * w12.x * w3.y;
    return r / (w12.x * w0.y + w0.x * w12.y + w12.x * w12.y + w3.x * w12.y + w12.x * w3.y);
}

[numthreads(8, 8, 1)] void LevarVel(uint3 id : SV_DispatchThreadID)
{
    float2 uv = (id.xy + .5) / Sim, v = Vel.SampleLevel(L, uv, 0);
    float2 q = uv - Dt * v / float2(Prop, 1), e = 1 / Sim;
    v = Vel.SampleLevel(L, q, 0);
    // Um pouco de viscosidade: sem ela a grade aparece como serrilhado na borda da tinta.
    v = lerp(v, .25 * (Vel.SampleLevel(L, q + float2(e.x, 0), 0) + Vel.SampleLevel(L, q - float2(e.x, 0), 0) + Vel.SampleLevel(L, q + float2(0, e.y), 0) + Vel.SampleLevel(L, q - float2(0, e.y), 0)), .22) * exp(-Perda * Dt);
    float2 p = uv * float2(Prop, 1);
    for (int k = 0; k < N; k++) { float2 d = p - Gotas[k].p; v += Gotas[k].v * exp(-dot(d, d) / (Gotas[k].r * Gotas[k].r)); }
    v += brisa(p) * Vento * Dt;
    float2 borda = min(uv, 1 - uv) * Sim; if (borda.x < 1.5) v.x = 0; if (borda.y < 1.5) v.y = 0;
    SaiV[id.xy] = v;
}
[numthreads(8, 8, 1)] void Girar(uint3 id : SV_DispatchThreadID)
{
    int2 i = id.xy, m = int2(Sim) - 1;
    Sai[i] = Vel[min(i + int2(1, 0), m)].y - Vel[max(i - int2(1, 0), 0)].y - Vel[min(i + int2(0, 1), m)].x + Vel[max(i - int2(0, 1), 0)].x;
}
// Devolve os redemoinhos pequenos que a conta borra.
[numthreads(8, 8, 1)] void Enrolar(uint3 id : SV_DispatchThreadID)
{
    int2 i = id.xy, m = int2(Sim) - 1; float c = A[i];
    float2 g = float2(abs(A[min(i + int2(1, 0), m)]) - abs(A[max(i - int2(1, 0), 0)]), abs(A[min(i + int2(0, 1), m)]) - abs(A[max(i - int2(0, 1), 0)]));
    g /= length(g) + 1e-4;
    SaiV[i] = Vel[i] + Giro * Dt * c * float2(g.y, -g.x);
}
[numthreads(8, 8, 1)] void Divergir(uint3 id : SV_DispatchThreadID)
{
    int2 i = id.xy, m = int2(Sim) - 1;
    Sai[i] = .5 * (Vel[min(i + int2(1, 0), m)].x - Vel[max(i - int2(1, 0), 0)].x + Vel[min(i + int2(0, 1), m)].y - Vel[max(i - int2(0, 1), 0)].y);
}
[numthreads(8, 8, 1)] void Pressao(uint3 id : SV_DispatchThreadID)
{
    int2 i = id.xy, m = int2(Sim) - 1;
    Sai[i] = .25 * (A[min(i + int2(1, 0), m)] + A[max(i - int2(1, 0), 0)] + A[min(i + int2(0, 1), m)] + A[max(i - int2(0, 1), 0)] - B[i]);
}
[numthreads(8, 8, 1)] void Projetar(uint3 id : SV_DispatchThreadID)
{
    int2 i = id.xy, m = int2(Sim) - 1;
    SaiV[i] = Vel[i] - .5 * float2(A[min(i + int2(1, 0), m)] - A[max(i - int2(1, 0), 0)], A[min(i + int2(0, 1), m)] - A[max(i - int2(0, 1), 0)]);
}
[numthreads(8, 8, 1)] void LevarCor(uint3 id : SV_DispatchThreadID)
{
    float2 uv = (id.xy + .5) / Cor, r = float2(Prop, 1), p = uv * r;
    float2 meio = uv - .5 * Dt * Vel.SampleLevel(L, uv, 0) / r;       // ponto médio: curva sem quebrar
    float d = saturate(cubica(A, uv - Dt * Vel.SampleLevel(L, meio, 0) / r, Cor));
    for (int k = 0; k < N; k++) if (Gotas[k].tinta != 0)
    {
        float2 q = p - Gotas[k].p; float f = Gotas[k].tinta > 1 ? smoothstep(Gotas[k].r, Gotas[k].r - .004, length(q)) : exp(-dot(q, q) / (Gotas[k].r * Gotas[k].r * .5)); // acima de 1, disco de borda firme
        d = lerp(d, Gotas[k].valor, saturate(Gotas[k].tinta * f));
    }
    d = lerp(d, B.SampleLevel(L, uv, 0), 1 - exp(-Volta * Dt));
    Sai[id.xy] = d;
}

struct V { float4 p : SV_Position; float2 uv : TEXCOORD; };
V Vertice(uint i : SV_VertexID) { V o; o.uv = float2((i << 1) & 2, i & 2); o.p = float4(o.uv * float2(2, -2) + float2(-1, 1), 0, 1); return o; }
static const float Fora = .08;                 // a água continua além da tela: ninguém vê a parede
float lente(float2 p)
{
    p -= Lente.xy; float2 n = p / Lente.zw, m = Lente.zw + Curva.yz * (1 - saturate(n.yx * n.yx));
    if (p.y < 0) { float b = (p.x - Bossa.x) / Bossa.z; m.y += Bossa.y * exp(-b * b); }
    float2 q = abs(p) - m + Curva.x; return length(max(q, 0)) + min(max(q.x, q.y), 0) - Curva.x;
}
float corante(float2 uv) { return A.SampleLevel(L, uv, 0); }
float tom(float2 uv, float luzes)
{
    float2 e = 1.5 / Cor; float d = cubica(A, uv, Cor), c = 0;
    float2 g = float2(corante(uv + float2(e.x, 0)) - corante(uv - float2(e.x, 0)), corante(uv + float2(0, e.y)) - corante(uv - float2(0, e.y)));
    float luz = luzes * (dot(normalize(float3(-g * 3, 1)), normalize(float3(-.5, -.7, .8))) - .681);
    if (Modo.x > .001) c += Modo.x * (lerp(.018, .955, pow(smoothstep(0, .95, d), 1.25)) + luz * .30 * smoothstep(0, .25, d));
    if (Modo.y > .001) c += Modo.y * (lerp(.965, .02, smoothstep(.02, .85, d)) + luz * .28 * smoothstep(0, .3, d));
    if (Modo.z > .001 || Modo.w > .001)
    {
        // Olha mais longe: a fumaça não tem borda e o metal precisa de relevo largo.
        float s = 0; float2 G = 0;
        for (int k = 0; k < 16; k++) { float a = k * 2.4, r = 26 * sqrt((k + .5) / 16); float2 o = float2(cos(a), sin(a)); float v = corante(uv + o * r / Cor); s += v / 16; G += o * v / 8; }
        float veu = .075 + .52 * pow(s, 1.5) + .10 * d * s + luz * .05;
        float3 n = normalize(float3(-G * 2.6 - g * .8, .62));
        float alto = n.y * .5 + .5 + n.x * .12, metal = .60 + .30 * sin(alto * 9.5 + 1.1) + .22 * smoothstep(.62, .95, 1 - alto) - .34 * smoothstep(.52, .60, alto) * (1 - smoothstep(.60, .80, alto));
        metal = lerp(.80 - .10 * uv.y, metal, saturate(length(G) * 5 + s * .5)) + pow(saturate(dot(n, normalize(float3(-.45, -.6, .66)))), 40) * .5 * luzes;
        c += Modo.z * veu + Modo.w * metal;
    }
    return saturate(c);
}
float4 Pintar(V i) : SV_Target
{
    float2 tela; Letra.GetDimensions(tela.x, tela.y);
    float2 uv = Fora + i.uv * (1 - 2 * Fora), agua = Vel.SampleLevel(L, uv, 0);
    float c = tom(uv, 1), claro = Modo.y + Modo.w, base = dot(Modo, float4(.045, .97, .12, .93));
    // Em volta do texto miúdo a tinta se abre, senão ele some no desenho. A hora fica sem isso: ela inverte.
    float veu = Letra.SampleLevel(L, i.uv, 0).g * smoothstep(0, .7, Letras);
    c = lerp(c, dot(Modo, float4(.018, .965, .075, .80 - .10 * uv.y)), veu);
    // As letras estão dentro da água: a corrente as empurra e elas voltam.
    float2 derrete = (float2(ruido(i.uv * float2(34, 20) + Tempo), ruido(i.uv * float2(34, 20) - Tempo + 50)) - .5) * (1 - Letras) * .09;
    float x = Letra.SampleLevel(L, i.uv - clamp(agua, -1, 1) * float2(1 / Prop, 1) * .035 + derrete, 0).r * smoothstep(0, .7, Letras);
    c = lerp(c, lerp(.985, .015, smoothstep(.44, .50, c)), x);
    if (Curva.w > 0)
    {
        float2 p = i.uv * tela; float s = lente(p);
        if (s > 0) c = lerp(c, c * (1 - .5 * exp(-s / 16)), Curva.w * (1 - .7 * claro));
        else
        {
            float2 g = normalize(float2(lente(p + float2(1, 0)) - lente(p - float2(1, 0)), lente(p + float2(0, 1)) - lente(p - float2(0, 1))) + 1e-5);
            float borda = saturate(1 + s / 22), curva = borda * borda;
            // Vidro fosco no meio, lente na borda: a tinta de fora entra dobrada.
            float2 q = p - g * curva * 46; float v = 0;
            for (int k = 0; k < 12; k++) { float a = k * 2.4, r = (1 - curva) * 15 * sqrt((k + .5) / 12); v += tom(Fora + (q + r * float2(cos(a), sin(a))) / tela * (1 - 2 * Fora), 0); }
            v = lerp(base, v / 12, .15 + .5 * curva * borda);
            v += pow(borda, 5) * (.10 + .30 * saturate(dot(g, float2(-.45, -.89)))) * lerp(1, .5, claro);
            c = lerp(c, v, Curva.w * saturate(-s));
        }
    }
    c += (h21(i.p.xy + frac(Tempo)) - .5) * (1.6 / 255);               // sem isso o degradê faz faixas
    return float4(saturate(c).xxx, 1);
}
