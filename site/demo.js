const field = document.querySelector('.field')
const button = document.querySelector('button')
const statusLine = document.querySelector('[role=status]')
const mergeLabel = button.textContent
let drag

function show(done, side = 1) {
  field.style.setProperty('--start', side * 90 + '%')
  field.classList.toggle('done', done)
  field.classList.toggle('running', done)
  button.textContent = done ? button.dataset.replay : mergeLabel
  const moving = done && !matchMedia('(prefers-reduced-motion: reduce)').matches
  statusLine.textContent = moving ? '' : done ? button.dataset.result : button.dataset.instruction
}
field.addEventListener('animationstart', e => {
  if (e.animationName === 'crack') statusLine.textContent = button.dataset.result
})
show(false)
button.hidden = false
button.onclick = () => show(!field.classList.contains('done'))

for (const toy of field.querySelectorAll('.toy')) {
  toy.onpointerdown = e => {
    if (drag || e.button !== 0) return
    toy.setPointerCapture(e.pointerId)
    drag = e
  }
  toy.onpointermove = e => {
    if (drag?.pointerId !== e.pointerId) return
    toy.style.transform = `translate(${e.clientX-drag.clientX}px,${e.clientY-drag.clientY}px)`
  }
  toy.onlostpointercapture = () => {
    toy.style.transform = ''
    drag = null
  }
  toy.onpointerup = e => {
    if (drag?.pointerId !== e.pointerId) return
    const other = toy.nextElementSibling ? toy.parentNode.lastElementChild : toy.parentNode.firstElementChild
    const r = other.getBoundingClientRect()
    if (e.clientX >= r.left && e.clientX <= r.right && e.clientY >= r.top && e.clientY <= r.bottom)
      show(true, toy.nextElementSibling ? 1 : -1)
  }
}
