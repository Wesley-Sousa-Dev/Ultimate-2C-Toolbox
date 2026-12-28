"""Corpo do controle em 3D, a partir do contorno do manual oficial.
uso: python modelo.py front-1.png assets/corpo.js   (front-1.png = página 1 do manual a 700 dpi, recorte 600,1300,1700x1100)
Unidade: 1 = 100 px do desenho; origem no meio do controle (px 795, 500); z para a frente."""
import sys, base64, json
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from scipy.sparse import coo_matrix
from scipy.sparse.linalg import spsolve

img = np.array(Image.open(sys.argv[1]).convert('L')) < 140
free = ~img
lab, _ = nd.label(free)
fora = lab == lab[5, 5]
# regiões brancas soltas entre os tracejados ficam ligadas ao lado de fora
corpo_tudo = nd.binary_opening(nd.binary_fill_holes(~fora), iterations=9)
lab2, n = nd.label(corpo_tudo); tam = nd.sum(corpo_tudo, lab2, range(1, n+1)); corpo_tudo = lab2 == 1+int(np.argmax(tam))
def regiao(x, y): return nd.binary_dilation(lab == lab[y, x], iterations=4)
ombroE, ombroD = regiao(430, 90), regiao(1160, 90)
corpo = nd.binary_opening(corpo_tudo & ~ombroE & ~ombroD, iterations=6)
corpo = corpo | corpo[:, ::-1][:, [min(max(c+(2*795-1699), 0), 1699) for c in range(1700)]] if False else corpo
print('corpo px', np.argwhere(corpo).min(0), np.argwhere(corpo).max(0), 'ombro', np.argwhere(ombroE).min(0), np.argwhere(ombroE).max(0))

esp = 795-np.arange(1, 795); corpo[:, 796:796+794] = corpo[:, esp]   # os dois lados iguais
def poisson(m):
    idx = -np.ones(m.shape, int); idx[m] = np.arange(m.sum()); ys, xs = np.nonzero(m); k = np.arange(len(ys))
    r, c, v = [k], [k], [np.full(len(k), 4.)]
    for dy, dx in ((1,0),(-1,0),(0,1),(0,-1)):
        j = idx[ys+dy, xs+dx]; ok = j >= 0; r.append(k[ok]); c.append(j[ok]); v.append(np.full(ok.sum(), -1.))
    A = coo_matrix((np.concatenate(v), (np.concatenate(r), np.concatenate(c)))).tocsc()
    u = np.zeros(m.shape); u[m] = spsolve(A, np.ones(len(k))); return u

def malha(m, passo_px, hz, perfil, zlim):
    """rede de superfícies sobre g(x,y,z) < 0 dentro"""
    p = passo_px; sm = nd.gaussian_filter(m.astype(float), p*.6)[::p, ::p]; mm = sm > .5; mm[0]=mm[-1]=False; mm[:,0]=mm[:,-1]=False
    h = p/100.; u = poisson(mm)*h*h
    d = nd.distance_transform_edt(~mm)*h
    X = (np.arange(mm.shape[1])*p-795)/100.; Y = (500-np.arange(mm.shape[0])*p)/100.
    # borda sem degraus: distância medida na imagem inteira, vezes a razão u/distância, que varia devagar
    df = nd.gaussian_filter(nd.distance_transform_edt(m)-nd.distance_transform_edt(~m), p*1.1)[::p, ::p]/100.
    ok = mm & (df > 1.5*h); q = np.where(ok, u/np.maximum(df, 1e-6), 0); peso = nd.gaussian_filter(ok.astype(float), 3); q = nd.gaussian_filter(q, 3)/np.maximum(peso, 1e-6)
    ii = nd.distance_transform_edt(peso < .05, return_distances=False, return_indices=True); q = q[tuple(ii)]; mist = np.clip((df-3*h)/(4*h), 0, 1)
    sub = np.where(df > 0, (1-mist)*df*q+mist*u, df*.3)
    XX, YY = np.meshgrid(X, Y); zc, F2, B2, Hf, Hb = perfil(XX, YY, sub)
    Z = np.arange(zlim[0], zlim[1]+hz, hz)
    dz = Z[None, None, :]-zc[..., None]
    g = np.where(dz > 0, (dz/Hf[..., None])**2-F2[..., None], (dz/Hb[..., None])**2-B2[..., None])
    s = g < 0; ny, nx, nz = g.shape
    c = np.zeros((ny-1, nx-1, nz-1), int)
    for a in (0,1):
        for b in (0,1):
            for e in (0,1): c += s[a:ny-1+a, b:nx-1+b, e:nz-1+e]
    at = (c > 0) & (c < 8); ID = -np.ones(at.shape, int); ID[at] = np.arange(at.sum()); I, J, K = np.nonzero(at)
    acc = np.zeros((len(I), 3)); cnt = np.zeros(len(I))
    cor = [(a,b,e) for a in (0,1) for b in (0,1) for e in (0,1)]
    for p0 in cor:
        for ax in range(3):
            if p0[ax]: continue
            p1 = list(p0); p1[ax] = 1
            g0 = g[I+p0[0], J+p0[1], K+p0[2]]; g1 = g[I+p1[0], J+p1[1], K+p1[2]]; ok = (g0 < 0) != (g1 < 0)
            t = np.where(ok, g0/np.where(ok, g0-g1, 1), 0); q = np.array(p0, float)[None]+t[:, None]*np.eye(3)[ax][None]
            acc += np.where(ok[:, None], q, 0); cnt += ok
    v = acc/cnt[:, None]; fy, fx, fz = I+v[:,0], J+v[:,1], K+v[:,2]
    P = np.stack([np.interp(fx, np.arange(len(X)), X), np.interp(fy, np.arange(len(Y)), Y), np.interp(fz, np.arange(len(Z)), Z)], 1)
    T = []
    def quad(a, b, c_, d_, flip):
        ok = (a>=0)&(b>=0)&(c_>=0)&(d_>=0); a,b,c_,d_,flip = a[ok],b[ok],c_[ok],d_[ok],flip[ok]
        b2 = np.where(flip, d_, b); d2 = np.where(flip, b, d_); T.append(np.stack([a,b2,c_],1)); T.append(np.stack([a,c_,d2],1))
    y,x,z = np.nonzero(s[:-1,1:-1,1:-1] != s[1:,1:-1,1:-1]); x+=1; z+=1; quad(ID[y,x-1,z-1],ID[y,x,z-1],ID[y,x,z],ID[y,x-1,z], s[y,x,z])
    y,x,z = np.nonzero(s[1:-1,:-1,1:-1] != s[1:-1,1:,1:-1]); y+=1; z+=1; quad(ID[y-1,x,z-1],ID[y-1,x,z],ID[y,x,z],ID[y,x,z-1], s[y,x,z])
    y,x,z = np.nonzero(s[1:-1,1:-1,:-1] != s[1:-1,1:-1,1:]); y+=1; x+=1; quad(ID[y-1,x-1,z],ID[y,x-1,z],ID[y,x,z],ID[y-1,x,z], s[y,x,z])
    T = np.concatenate(T)
    # alisa de leve (Taubin), sem encolher
    e = np.unique(np.sort(np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]),1),axis=0); N=len(P)
    A = coo_matrix((np.ones(2*len(e)),(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),shape=(N,N)).tocsr(); gr = np.asarray(A.sum(1)).ravel()[:,None]
    for _ in range(12):
        for l in (.5,-.53): P = P+l*(A@P/gr-P)
    n = np.cross(P[T[:,1]]-P[T[:,0]], P[T[:,2]]-P[T[:,0]]); vol = (P[T[:,0]]*n).sum()/6
    if vol < 0: T = T[:, ::-1]
    nn = np.zeros_like(P); n = np.cross(P[T[:,1]]-P[T[:,0]], P[T[:,2]]-P[T[:,0]])
    for i in range(3): np.add.at(nn, T[:,i], n)
    for _ in range(14): nn = nn/np.maximum(np.linalg.norm(nn,axis=1,keepdims=True),1e-9); nn = nn+A@nn/gr
    nn /= np.linalg.norm(nn,axis=1,keepdims=True)
    zi = nd.map_coordinates(zc, [np.interp(P[:,1],Y[::-1],np.arange(len(Y))[::-1]), np.interp(P[:,0],X,np.arange(len(X)))], order=1)
    topo = lambda x, y: (lambda q: float(P[q,2].max()) if len(q) else None)(np.nonzero((np.hypot(P[:,0]-x,P[:,1]-y) < .13))[0])
    print('vértices', len(P), 'triângulos', len(T), 'z', P[:,2].min().round(2), P[:,2].max().round(2))
    return P, nn, T, P[:,2]-zi, topo

suav = lambda x, a, b: (lambda t: t*t*(3-2*t))(np.clip((x-a)/(b-a), 0, 1))
def perfil_corpo(X, Y, u):
    baixo = suav(-Y, .2, 4.8)                       # 0 em cima, 1 na ponta das alças
    zc = -.55 - 1.15*baixo**1.3
    r = np.sqrt(np.maximum(u, 0)); s = np.sign(u)
    F = np.where(u > 0, np.tanh(1.55*r)**2, u*2.4); B = np.where(u > 0, np.tanh(1.05*r)**2, u*1.1)
    return zc, F, B, 1.62-.12*baixo, 2.15+.55*baixo
def perfil_ombro(X, Y, u):
    r = np.sqrt(np.maximum(u, 0)); F = np.where(u > 0, np.tanh(5.5*r)**2, u*30)
    return np.full(X.shape, -.95), F, F, np.full(X.shape, .95), np.full(X.shape, .75)

b64 = lambda a: base64.b64encode(a.tobytes()).decode()
def pacote(P, n, T, s): return dict(p=b64(np.round(P*4000).astype('<i2')), n=b64(np.round(n*127).astype('i1')), i=b64(T.astype('<u4')), s=b64(np.round(np.clip(s,-3,3)*8000).astype('<i2')))
P,n,T,s,topo = malha(corpo, 8, .08, perfil_corpo, (-4.6, 1.4))
saida = dict(corpo=pacote(P,n,T,s))
pos = dict(LS=(412,324),RS=(976,534),DP=(612,535),Y=(1174,228),X=(1080,322),B=(1268,322),A=(1174,417),VIEW=(621,210),HOME=(794,210),MENU=(967,210),MAP=(704,309),STAR=(883,309),LED=(794,309))
saida['pos'] = {k: [(x-795)/100, (500-y)/100, round(topo((x-795)/100,(500-y)/100),3)] for k,(x,y) in pos.items()}
print(saida['pos'])
def baixar(m, dy): # o ombro continua para dentro do corpo
    o = m.copy()
    for i in range(1, dy): o |= np.roll(m, i, 0)
    return o
P,n,T,s,_ = malha(baixar(ombroE, 34), 5, .06, perfil_ombro, (-2., .3)); saida['ombro'] = pacote(P,n,T,s)
open(sys.argv[2], 'w').write('export default '+json.dumps(saida)+'\n')
