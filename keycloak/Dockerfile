# Keycloak with the animal realm baked in (Milestone 5, decision D7).
# The Aspire AppHost builds this image, so the same realm runs locally and on Azure.
FROM quay.io/keycloak/keycloak:26.0.7

# The realm has placeholders such as ${ANIMAL_CLIENT_SECRET}. Keycloak fills them from environment
# variables when it imports the realm, so no secret or password is stored in this image.
COPY animal-realm.json /opt/keycloak/data/import/animal-realm.json

# Dev mode: plain HTTP inside the container and Keycloak's own internal database. On Azure, the
# Container Apps ingress adds HTTPS in front. --import-realm loads the realm on first start.
ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
CMD ["start-dev", "--http-port=8080", "--import-realm"]
