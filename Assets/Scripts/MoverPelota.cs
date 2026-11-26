using UnityEngine;

public class MoverPelota : MonoBehaviour
{
    private Transform miTrasform;
    public int velocidad;
    public Vector3 _velocidad;
    public GameObject server;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        miTrasform = this.transform;
    }

    // Update is called once per frame
    void Update()
    {
        miTrasform.Translate(_velocidad * velocidad * Time.deltaTime);
        server.GetComponent<Server>().EnviarPosPelota(miTrasform.position);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.transform.tag.Equals("jugador"))
        {
            _velocidad.x *= -1;
        }else if (collision.transform.tag.Equals("izquierda"))
        {
            _velocidad.x *= -1;
            int numJugador = 1;
            server.GetComponent<Server>().EnviarGol(numJugador);

            miTrasform.position = Vector3.zero;
            velocidad = 0;
            Invoke("restartPelota", 2f);
        }
        else if (collision.transform.tag.Equals("derecha"))
        {
            _velocidad.x *= -1;
            int numJugador = 0;
            server.GetComponent<Server>().EnviarGol(numJugador);

            miTrasform.position = Vector3.zero;
            velocidad = 0;
            Invoke("restartPelota", 2f);
        }
        else if (collision.transform.tag.Equals("arriba-abajo"))
        {
            _velocidad.y *= -1;
        }
    }

    public void restartPelota()
    {
        velocidad = 4;
    }
}
