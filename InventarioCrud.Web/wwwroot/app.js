const vistaLogin = document.getElementById('vista-login');
const vistaDashboard = document.getElementById('vista-dashboard');
const formLogin = document.getElementById('form-login');
const loginAlerta = document.getElementById('login-alerta');
const btnLogout = document.getElementById('btn-logout');

const formProducto = document.getElementById('form-producto');
const tituloFormulario = document.getElementById('titulo-formulario');
const inputId = document.getElementById('producto-id');
const inputNombre = document.getElementById('prod-nombre');
const inputCategoria = document.getElementById('prod-categoria');
const inputPrecio = document.getElementById('prod-precio');
const inputStock = document.getElementById('prod-stock');
const formAlerta = document.getElementById('form-alerta');
const btnCancelarEdicion = document.getElementById('btn-cancelar-edicion');

const tbodyProductos = document.getElementById('tbody-productos');
const contadorProductos = document.getElementById('contador-productos');
const tablaAlerta = document.getElementById('tabla-alerta');
const inputBuscar = document.getElementById('input-buscar');
const btnBuscar = document.getElementById('btn-buscar');
const btnLimpiarBusqueda = document.getElementById('btn-limpiar-busqueda');

function mostrarAlerta(elemento, mensaje, tipo = 'error') {
    elemento.textContent = mensaje;
    elemento.className = `alerta ${tipo === 'exito' ? 'alerta-exito' : 'alerta-error'}`;
    elemento.classList.remove('oculto');
}

function ocultarAlerta(elemento) {
    elemento.classList.add('oculto');
    elemento.textContent = '';
}

function actualizarVistaAuth() {
    const usuario = sessionStorage.getItem('usuarioInventario');
    if (usuario) {
        vistaLogin.classList.add('oculto');
        vistaDashboard.classList.remove('oculto');
        document.getElementById('usuario-activo').textContent = `Usuario: ${usuario}`;
        cargarProductos();
    } else {
        vistaDashboard.classList.add('oculto');
        vistaLogin.classList.remove('oculto');
    }
}

formLogin.addEventListener('submit', async (e) => {
    e.preventDefault();
    ocultarAlerta(loginAlerta);

    const usuario = document.getElementById('login-usuario').value.trim();
    const password = document.getElementById('login-password').value;

    if (!usuario || !password) {
        mostrarAlerta(loginAlerta, 'Debe ingresar usuario y contraseña.');
        return;
    }

    try {
        const res = await fetch('/api/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ usuario, password })
        });
        const data = await res.json();

        if (res.ok && data.exito) {
            sessionStorage.setItem('usuarioInventario', data.usuario);
            formLogin.reset();
            actualizarVistaAuth();
        } else {
            mostrarAlerta(loginAlerta, data.mensaje || 'Error al iniciar sesión.');
        }
    } catch (err) {
        mostrarAlerta(loginAlerta, 'Error de conexión con el servidor.');
    }
});

btnLogout.addEventListener('click', () => {
    sessionStorage.removeItem('usuarioInventario');
    resetearFormulario();
    actualizarVistaAuth();
});

async function cargarProductos(filtro = '') {
    try {
        const url = filtro ? `/api/productos?q=${encodeURIComponent(filtro)}` : '/api/productos';
        const res = await fetch(url);
        const productos = await res.json();

        tbodyProductos.innerHTML = '';
        contadorProductos.textContent = `Mostrando ${productos.length} producto(s)`;

        if (productos.length === 0) {
            tbodyProductos.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;">No se encontraron productos registrados.</td></tr>';
            return;
        }

        productos.forEach((p) => {
            const tr = document.createElement('tr');
            tr.setAttribute('data-producto-id', p.id);
            tr.innerHTML = `
                <td>${p.id}</td>
                <td class="col-nombre">${escapeHtml(p.nombre)}</td>
                <td class="col-categoria">${escapeHtml(p.categoria)}</td>
                <td class="col-precio">RD$ ${Number(p.precio).toFixed(2)}</td>
                <td class="col-stock">${p.stock}</td>
                <td class="acciones-celda">
                    <button type="button" class="btn btn-sm btn-edit" data-accion="editar" data-id="${p.id}">Editar</button>
                    <button type="button" class="btn btn-sm btn-delete" data-accion="eliminar" data-id="${p.id}">Eliminar</button>
                </td>
            `;
            tbodyProductos.appendChild(tr);
        });
    } catch (err) {
        mostrarAlerta(tablaAlerta, 'Error al cargar la lista de productos.');
    }
}

formProducto.addEventListener('submit', async (e) => {
    e.preventDefault();
    ocultarAlerta(formAlerta);
    ocultarAlerta(tablaAlerta);

    const id = inputId.value;
    const nombre = inputNombre.value.trim();
    const categoria = inputCategoria.value.trim();
    const precioRaw = inputPrecio.value;
    const stockRaw = inputStock.value;

    if (!nombre) {
        mostrarAlerta(formAlerta, 'El nombre del producto es obligatorio.');
        return;
    }
    if (nombre.length < 2 || nombre.length > 60) {
        mostrarAlerta(formAlerta, 'El nombre debe tener entre 2 y 60 caracteres.');
        return;
    }
    if (!categoria) {
        mostrarAlerta(formAlerta, 'La categoría es obligatoria.');
        return;
    }
    if (categoria.length > 40) {
        mostrarAlerta(formAlerta, 'La categoría no puede exceder 40 caracteres.');
        return;
    }

    const precio = parseFloat(precioRaw);
    if (isNaN(precio) || precio <= 0 || precio > 1000000) {
        mostrarAlerta(formAlerta, 'El precio debe ser mayor a 0 y menor o igual a 1,000,000.');
        return;
    }

    const stock = Number(stockRaw);
    if (stockRaw === '' || !Number.isInteger(stock) || stock < 0 || stock > 100000) {
        mostrarAlerta(formAlerta, 'El stock debe ser un entero entre 0 y 100,000 unidades.');
        return;
    }

    const payload = { nombre, categoria, precio, stock };
    const esEdicion = Boolean(id);
    const url = esEdicion ? `/api/productos/${id}` : '/api/productos';
    const method = esEdicion ? 'PUT' : 'POST';

    try {
        const res = await fetch(url, {
            method,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });
        const data = await res.json();

        if (res.ok && data.exito) {
            mostrarAlerta(formAlerta, data.mensaje, 'exito');
            resetearFormulario(false);
            await cargarProductos(inputBuscar.value.trim());
        } else {
            mostrarAlerta(formAlerta, data.mensaje || 'No se pudo guardar el producto.');
        }
    } catch (err) {
        mostrarAlerta(formAlerta, 'Error de comunicación con el servidor.');
    }
});

tbodyProductos.addEventListener('click', async (e) => {
    const btn = e.target.closest('button[data-accion]');
    if (!btn) return;

    const accion = btn.getAttribute('data-accion');
    const id = btn.getAttribute('data-id');

    if (accion === 'editar') {
        ocultarAlerta(formAlerta);
        ocultarAlerta(tablaAlerta);
        const res = await fetch(`/api/productos/${id}`);
        if (res.ok) {
            const p = await res.json();
            inputId.value = p.id;
            inputNombre.value = p.nombre;
            inputCategoria.value = p.categoria;
            inputPrecio.value = p.precio;
            inputStock.value = p.stock;
            tituloFormulario.textContent = `Editar Producto #${p.id}`;
            document.getElementById('btn-guardar-producto').textContent = 'Actualizar Producto';
            btnCancelarEdicion.classList.remove('oculto');
        }
    } else if (accion === 'eliminar') {
        ocultarAlerta(tablaAlerta);
        const res = await fetch(`/api/productos/${id}`, { method: 'DELETE' });
        const data = await res.json();
        if (res.ok && data.exito) {
            mostrarAlerta(tablaAlerta, data.mensaje, 'exito');
            if (inputId.value === id) resetearFormulario();
            await cargarProductos(inputBuscar.value.trim());
        } else {
            mostrarAlerta(tablaAlerta, data.mensaje || 'No se pudo eliminar el producto.');
        }
    }
});

btnCancelarEdicion.addEventListener('click', () => {
    resetearFormulario();
});

btnBuscar.addEventListener('click', () => {
    ocultarAlerta(tablaAlerta);
    cargarProductos(inputBuscar.value.trim());
});

btnLimpiarBusqueda.addEventListener('click', () => {
    inputBuscar.value = '';
    ocultarAlerta(tablaAlerta);
    cargarProductos();
});

function resetearFormulario(limpiarAlerta = true) {
    formProducto.reset();
    inputId.value = '';
    tituloFormulario.textContent = 'Registrar Producto';
    document.getElementById('btn-guardar-producto').textContent = 'Guardar Producto';
    btnCancelarEdicion.classList.add('oculto');
    if (limpiarAlerta) ocultarAlerta(formAlerta);
}

function escapeHtml(texto) {
    const div = document.createElement('div');
    div.textContent = texto;
    return div.innerHTML;
}

actualizarVistaAuth();
